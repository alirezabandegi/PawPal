// SPDX-License-Identifier: Apache-2.0
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Automation;
using PawPal.Core;
using PawPal.UITests;

const string petName = "Foundation Test Dog";
const string overlayTitle = "PawPal companion";

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: PawPal.UITests <path to extracted PawPal.exe>");
    return 2;
}

if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) || RuntimeInformation.OSArchitecture != Architecture.X64
    || !Environment.UserInteractive || Process.GetCurrentProcess().SessionId == 0)
{
    Console.Error.WriteLine("Run the smoke test in a signed-in Windows 11 x64 desktop session.");
    return 2;
}

string executable = Path.GetFullPath(args[0]);
string settingsDirectory = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PawPal");
string settingsFile = Path.Combine(settingsDirectory, "preferences.json");
if (!File.Exists(executable) || !Path.GetFileName(executable).Equals("PawPal.exe", StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("Point the smoke test at PawPal.exe in the extracted portable package.");
    return 2;
}

if (Directory.Exists(settingsDirectory) || Process.GetProcessesByName("PawPal").Length != 0)
{
    Console.Error.WriteLine("Use a disposable Windows profile with no PawPal data directory or running PawPal process.");
    return 2;
}

Process? app = null;
bool? initialAnimations = null;
try
{
    initialAnimations = Desktop.ClientAnimationsEnabled();
    Desktop.SetClientAnimations(false);
    app = StartCandidate();
    var dashboard = Window(app, "PawPal");
    ((SelectionItemPattern)Control(dashboard, "DogChoice").GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    ((ValuePattern)Control(dashboard, "CompanionName").GetCurrentPattern(ValuePattern.Pattern)).SetValue(petName);
    Invoke(dashboard, "ApplyCompanion");

    WaitFor(() => ReadPreferences() is { Name: petName, Species: Species.Dog }, "dog adoption to be saved");
    Invoke(dashboard, "ApplyPreset");
    WaitFor(() => ReadPreferences() is { Region: not null }, "corner preset to be saved");
    Console.WriteLine("PASS  Product launch, dog adoption, and corner preset");

    Invoke(dashboard, "EditHabitat");
    var editor = Window(app, "Choose a desktop habitat");
    WaitFor(() => Desktop.FindVisibleWindow(app.Id, overlayTitle) == 0, "overlay to hide during editing");
    Invoke(editor, "SaveRegion");
    WaitFor(() => Desktop.FindVisibleWindow(app.Id, "Choose a desktop habitat") == 0, "habitat editor to close");
    dashboard = Window(app, "PawPal");
    var habitat = ReadPreferences()!.Region!.Value;
    var overlay = OverlayWindow(app);
    Assert(Desktop.HasStyles(overlay, Desktop.Layered | Desktop.NoActivate | Desktop.ToolWindow),
        "The pet window is missing required native styles.");
    Assert(!Desktop.HasStyles(overlay, Desktop.Transparent), "Full click-through should start disabled.");

    var observe = Stopwatch.StartNew();
    while (observe.Elapsed < TimeSpan.FromSeconds(4))
    {
        var bounds = Desktop.Bounds(overlay);
        Assert(bounds.Width == 96 && bounds.Height == 96 && habitat.Contains(bounds),
            $"Overlay bounds {bounds} exceed the expected 96 × 96 pixels inside habitat {habitat}.");
        Thread.Sleep(40);
    }
    Console.WriteLine("PASS  Habitat editor opens and saves, with bounded native overlay geometry and styles");

    VerifyMotion(overlay, habitat, expectMovement: true);
    Console.WriteLine("PASS  The pet moves with Windows Animation effects off");
    Toggle(dashboard, "MotionChoice");
    WaitFor(() => ReadPreferences() is { ReducedMotion: true }, "reduced motion to save");
    Thread.Sleep(500);
    VerifyMotion(overlay, habitat, expectMovement: false);

    Desktop.SetClientAnimations(true);
    VerifyMotion(overlay, habitat, expectMovement: false);
    Toggle(dashboard, "MotionChoice");
    WaitFor(() => ReadPreferences() is { ReducedMotion: false }, "normal motion to save");
    VerifyMotion(overlay, habitat, expectMovement: true);
    Console.WriteLine("PASS  PawPal’s motion preference controls movement at both Windows settings");

    Invoke(dashboard, "CareFeed");
    WaitFor(() => ReadPreferences() is { Care.Journal: [{ Moment: CareMoment.Fed }, ..] }, "feeding to save");
    Console.WriteLine("PASS  Feeding saves a local care journal entry");

    Toggle(dashboard, "ThroughChoice");
    WaitFor(() => Desktop.HasStyles(overlay, Desktop.Transparent), "full click-through style to apply");
    Toggle(dashboard, "MotionChoice");
    WaitFor(() => ReadPreferences() is { ClickThrough: true, ReducedMotion: true }, "overlay preferences to save");
    Console.WriteLine("PASS  Full click-through style and reduced-motion preference");

    var firstLaunch = app;
    app = null;
    StopCandidate(firstLaunch);
    app = StartCandidate();
    dashboard = Window(app, "PawPal");
    var restored = (ValuePattern)Control(dashboard, "CompanionName").GetCurrentPattern(ValuePattern.Pattern);
    Assert(restored.Current.Value == petName, "The dashboard did not restore the saved pet name.");
    AssertOn(dashboard, "ThroughChoice");
    AssertOn(dashboard, "MotionChoice");
    overlay = OverlayWindow(app);
    WaitFor(() => Desktop.HasStyles(overlay, Desktop.Transparent) && habitat.Contains(Desktop.Bounds(overlay)),
        "saved habitat and click-through style to be active after restart");
    Console.WriteLine("PASS  Name, habitat, and overlay preferences persist after process restart");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine($"FAIL  {error.Message}");
    return 1;
}
finally
{
    try
    {
        if (app is not null)
            StopCandidate(app);
    }
    finally
    {
        if (initialAnimations is { } original)
            Desktop.SetClientAnimations(original);
    }
}

Process StartCandidate() =>
    Process.Start(new ProcessStartInfo(executable) { WorkingDirectory = Path.GetDirectoryName(executable)! })
    ?? throw new InvalidOperationException("Windows did not start PawPal.");

static void StopCandidate(Process process)
{
    using (process)
    {
        if (!process.HasExited)
        {
            process.Kill();
            if (!process.WaitForExit(5_000))
                throw new TimeoutException("Timed out stopping the PawPal process started by this test.");
        }
    }
}

Preferences? ReadPreferences()
{
    try
    {
        using var stream = File.Open(settingsFile, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        return JsonSerializer.Deserialize<Preferences>(stream);
    }
    catch (IOException)
    {
        return null;
    }
}

static AutomationElement Window(Process process, string title)
{
    nint handle = 0;
    WaitFor(() =>
    {
        if (process.HasExited)
            throw new InvalidOperationException($"PawPal exited with code {process.ExitCode} before opening {title}.");
        handle = Desktop.FindVisibleWindow(process.Id, title);
        return handle != 0;
    }, title);
    return AutomationElement.FromHandle(handle);
}

static void VerifyMotion(nint overlay, PixelRect habitat, bool expectMovement)
{
    var first = Desktop.Bounds(overlay);
    var watch = Stopwatch.StartNew();
    TimeSpan duration = TimeSpan.FromSeconds(expectMovement ? 35 : 3);
    while (watch.Elapsed < duration)
    {
        var current = Desktop.Bounds(overlay);
        Assert(habitat.Contains(current), "The pet moved outside its habitat.");
        if (current != first)
        {
            Assert(expectMovement, "The pet moved while PawPal's Reduce pet motion was on.");
            return;
        }
        Thread.Sleep(40);
    }
    Assert(!expectMovement, "The pet did not move while PawPal's Reduce pet motion was off.");
}

static nint OverlayWindow(Process process)
{
    nint overlay = 0;
    WaitFor(() => (overlay = Desktop.FindVisibleWindow(process.Id, overlayTitle)) != 0, overlayTitle);
    return overlay;
}

static AutomationElement Control(AutomationElement window, string id)
{
    var condition = new PropertyCondition(AutomationElement.AutomationIdProperty, id);
    AutomationElement? control = null;
    WaitFor(() => (control = window.FindFirst(TreeScope.Descendants, condition)) is not null, $"control {id}");
    return control!;
}

static void Invoke(AutomationElement window, string id) =>
    ((InvokePattern)Control(window, id).GetCurrentPattern(InvokePattern.Pattern)).Invoke();

static void Toggle(AutomationElement window, string id) =>
    ((TogglePattern)Control(window, id).GetCurrentPattern(TogglePattern.Pattern)).Toggle();

static void AssertOn(AutomationElement window, string id)
{
    var toggle = (TogglePattern)Control(window, id).GetCurrentPattern(TogglePattern.Pattern);
    Assert(toggle.Current.ToggleState == ToggleState.On, $"The dashboard did not restore {id}.");
}

static void WaitFor(Func<bool> ready, string condition)
{
    var clock = Stopwatch.StartNew();
    do
    {
        if (ready())
            return;
        Thread.Sleep(50);
    } while (clock.Elapsed < TimeSpan.FromSeconds(10));

    throw new TimeoutException($"Timed out waiting for {condition}.");
}

static void Assert(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
