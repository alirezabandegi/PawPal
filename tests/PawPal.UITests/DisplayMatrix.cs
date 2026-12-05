// SPDX-License-Identifier: Apache-2.0
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Automation;
using PawPal.Core;
using Forms = System.Windows.Forms;

namespace PawPal.UITests;

internal static class DisplayMatrix
{
    internal static int Run(string path, bool requireMixedDpi)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) || RuntimeInformation.OSArchitecture != Architecture.X64
            || !Environment.UserInteractive || Process.GetCurrentProcess().SessionId == 0)
            throw new InvalidOperationException("Run the display matrix on a signed-in Windows 11 x64 desktop.");

        string executable = Path.GetFullPath(path);
        string directory = Directory.CreateTempSubdirectory("pawpal-displays-").FullName;
        string preferences = Path.Combine(directory, "preferences.json");
        var displays = Forms.Screen.AllScreens.OrderBy(screen => !screen.Primary).ToArray();
        Require(displays.Length >= 2, "Extend the desktop across at least two active displays.");
        Require(Process.GetProcessesByName("PawPal").Length == 0, "Close the existing PawPal instance before running the display matrix.");
        var readings = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        Process? process = null;
        try
        {
            process = Launch();
            var dashboard = Window(process, "PawPal");
            for (int species = 0; species < 2; species++)
            {
                string name = species == 0 ? "Test Dog" : "Test Cat";
                Pattern<SelectionItemPattern>(dashboard, "id", species == 0 ? "DogChoice" : "CatChoice", SelectionItemPattern.Pattern).Select();
                Pattern<ValuePattern>(dashboard, "id", "CompanionName", ValuePattern.Pattern).SetValue(name);
                Invoke(dashboard, "ApplyCompanion");
                Wait(() => Saved()?.Name == name, $"adopt {name}");

                foreach (var display in displays)
                {
                    string label = display.DeviceName.Split((char)92).Last();
                    Select(dashboard, Match(dashboard, "name", "Habitat display"), label);
                    Invoke(dashboard, "ApplyPreset");
                    Wait(() => Saved() is { Region: not null } current && current.Monitor == display.DeviceName,
                        $"save preset for {label}");
                    var work = display.WorkingArea;
                    var workArea = new PixelRect(work.X, work.Y, work.Width, work.Height);
                    var habitat = Saved()!.Region!.Value;
                    Require(workArea.Contains(habitat), $"The saved habitat exceeds {label} work area.");

                    Invoke(dashboard, "EditHabitat");
                    var editor = Window(process, "Choose a desktop habitat");
                    nint handle = editor.Current.NativeWindowHandle;
                    try
                    {
                        Wait(() => Desktop.Bounds(handle) == workArea, $"editor covering {label} work area");
                    }
                    catch (InvalidOperationException error)
                    {
                        throw new InvalidOperationException($"Editor on {label}: expected {workArea}, got {Desktop.Bounds(handle)} at {GetDpiForWindow(handle)} DPI.", error);
                    }
                    uint dpi = GetDpiForWindow(handle);
                    Require(dpi > 0, $"DPI unavailable for {label}.");
                    readings[label] = dpi;
                    Invoke(editor, "SaveRegion");
                    Wait(() => Desktop.FindVisibleWindow(process.Id, "Choose a desktop habitat") == 0, "editor closing");
                    Require(Saved()?.Region == habitat, $"Saving the editor moved the habitat on {label}.");

                    for (int scale = 1; scale <= 3; scale++)
                    {
                        Select(dashboard, Match(dashboard, "id", "SizeChoice"), (scale * 48) + " px");
                        int pixels = scale * 48;
                        Wait(() => Saved()?.SpriteScale == scale, $"save {pixels}px scale");
                        nint overlay = Handle(process, "PawPal companion");
                        Wait(() =>
                        {
                            var bounds = Desktop.Bounds(overlay);
                            return bounds.Width == pixels && bounds.Height == pixels && habitat.Contains(bounds)
                                && GetDpiForWindow(overlay) == dpi;
                        }, $"place the {pixels}px sprite inside {label} at {dpi} DPI");
                        Invoke(dashboard, "CarePlay");
                        Observe(overlay, habitat, pixels, 800);
                    }

                    nint currentOverlay = Handle(process, "PawPal companion");
                    var motion = Pattern<TogglePattern>(dashboard, "id", "MotionChoice", TogglePattern.Pattern);
                    motion.Toggle();
                    Wait(() => Saved()?.ReducedMotion == true, "enable reduced motion");
                    Thread.Sleep(150);
                    var still = Desktop.Bounds(currentOverlay);
                    Observe(currentOverlay, habitat, 144, 500);
                    Require(Desktop.Bounds(currentOverlay) == still, "The overlay moved with reduced motion enabled.");
                    motion.Toggle();
                    Wait(() => Saved()?.ReducedMotion == false, "disable reduced motion");

                    var click = Pattern<TogglePattern>(dashboard, "id", "ThroughChoice", TogglePattern.Pattern);
                    click.Toggle();
                    Wait(() => Desktop.HasStyles(currentOverlay, Desktop.Transparent), "enable click-through");
                    click.Toggle();
                    Wait(() => !Desktop.HasStyles(currentOverlay, Desktop.Transparent), "disable click-through");
                    Console.WriteLine($"PASS {name} on {label} at {dpi * 100 / 96}% ({dpi} DPI), work area {workArea}, all sprite sizes, editor, reduced motion and click-through.");
                }
            }

            var before = Saved() ?? throw new InvalidOperationException("No profile was saved.");
            process.Kill();
            process.WaitForExit();
            process.Dispose();
            process = Launch();
            var restoredDashboard = Window(process, "PawPal");
            nint restoredOverlay = Handle(process, "PawPal companion");
            Wait(() => before.Region is { } restored && restored.Contains(Desktop.Bounds(restoredOverlay)), "restore the last monitor habitat after restart");
            Require(Saved()?.Monitor == before.Monitor && Saved()?.Region == before.Region, "The saved habitat selection changed after restart.");
            Console.WriteLine("PASS companion and destination display restored after restart.");
            if (requireMixedDpi)
                Require(readings.Values.Distinct().Count() >= 2, "Set two displays to different scaling percentages to qualify the mixed-DPI test.");

            if (Environment.GetEnvironmentVariable("PAWPAL_QA_APP_CAPTURE") is { Length: > 0 } evidence)
            {
                nint handle = restoredDashboard.Current.NativeWindowHandle;
                using var bitmap = Desktop.CaptureWindow(handle, Desktop.Bounds(handle), windowOnly: true);
                File.WriteAllBytes(Path.GetFullPath(evidence), Desktop.PngBytes(bitmap));
                Console.WriteLine("Captured the PawPal test dashboard.");
            }
            return 0;
        }
        finally
        {
            if (process is not null)
            {
                if (!process.HasExited)
                {
                    process.Kill();
                    process.WaitForExit();
                }
                process.Dispose();
            }
        }

        Process Launch()
        {
            var info = new ProcessStartInfo(executable) { WorkingDirectory = Path.GetDirectoryName(executable)! };
            info.ArgumentList.Add("--data-dir");
            info.ArgumentList.Add(directory);
            return Process.Start(info) ?? throw new InvalidOperationException("Windows did not launch PawPal.");
        }

        Preferences? Saved()
        {
            try
            {
                using var stream = File.Open(preferences, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                return JsonSerializer.Deserialize<Preferences>(stream);
            }
            catch (IOException)
            {
                return null;
            }
        }
    }

    private static void Observe(nint overlay, PixelRect habitat, int pixels, int milliseconds)
    {
        var clock = Stopwatch.StartNew();
        do
        {
            var bounds = Desktop.Bounds(overlay);
            Require(bounds.Width == pixels && bounds.Height == pixels && habitat.Contains(bounds),
                $"Sprite {bounds} left habitat {habitat} or changed scale.");
            Thread.Sleep(40);
        } while (clock.ElapsedMilliseconds < milliseconds);
    }

    private static AutomationElement Window(Process process, string title) => AutomationElement.FromHandle(Handle(process, title));

    private static nint Handle(Process process, string title)
    {
        nint handle = 0;
        Wait(() => !process.HasExited && (handle = Desktop.FindVisibleWindow(process.Id, title)) != 0, title);
        return handle;
    }

    private static AutomationElement Match(AutomationElement window, string kind, string value)
    {
        DashboardNavigation.Reveal(window, value);
        var property = kind == "id" ? AutomationElement.AutomationIdProperty : AutomationElement.NameProperty;
        AutomationElement? result = null;
        Wait(() => (result = window.FindFirst(TreeScope.Descendants, new PropertyCondition(property, value))) is not null, value);
        return result!;
    }

    private static void Select(AutomationElement root, AutomationElement comboBox, string text)
    {
        var popup = (ExpandCollapsePattern)comboBox.GetCurrentPattern(ExpandCollapsePattern.Pattern);
        popup.Expand();
        AutomationElement? item = null;
        Wait(() =>
        {
            var listItem = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem);
            item = comboBox.FindAll(TreeScope.Descendants, listItem).Cast<AutomationElement>()
                .FirstOrDefault(element => element.Current.Name.Contains(text, StringComparison.OrdinalIgnoreCase))
                ?? root.FindAll(TreeScope.Descendants, listItem).Cast<AutomationElement>()
                    .FirstOrDefault(element => element.Current.Name.Contains(text, StringComparison.OrdinalIgnoreCase));
            return item is not null;
        }, $"combo box choice {text}");
        ((SelectionItemPattern)item!.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        if (popup.Current.ExpandCollapseState == ExpandCollapseState.Expanded)
            popup.Collapse();
    }

    private static T Pattern<T>(AutomationElement window, string kind, string value, AutomationPattern pattern) =>
        (T)Match(window, kind, value).GetCurrentPattern(pattern);

    private static void Invoke(AutomationElement window, string id) =>
        Pattern<InvokePattern>(window, "id", id, InvokePattern.Pattern).Invoke();

    private static void Wait(Func<bool> ready, string condition)
    {
        var clock = Stopwatch.StartNew();
        while (!ready())
        {
            Require(clock.Elapsed < TimeSpan.FromSeconds(12), $"Timed out waiting for {condition}.");
            Thread.Sleep(60);
        }
    }

    private static void Require(bool result, string message)
    {
        if (!result)
            throw new InvalidOperationException(message);
    }

    [DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(nint hwnd);
}
