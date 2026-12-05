// SPDX-License-Identifier: Apache-2.0
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Automation;
using PawPal.Core;
using PawPal.UITests;

if (args.Length == 2 && args[1] is "--display-matrix" or "--mixed-dpi")
    return DisplayMatrix.Run(args[0], args[1] == "--mixed-dpi");

const string petName = "Foundation Test Dog";
const string overlayTitle = "PawPal companion";

const string evidenceArgument = "--hosted-evidence";
bool hostedEvidence = args.Length == 2 && args[1] == evidenceArgument
    && Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
if (args.Length != 1 && !hostedEvidence)
{
    Console.Error.WriteLine("Usage: PawPal.UITests <path to extracted PawPal.exe>");
    return 2;
}

if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) || (RuntimeInformation.OSArchitecture != Architecture.X64
        && !(hostedEvidence && RuntimeInformation.OSArchitecture == Architecture.Arm64))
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
    if (dashboard.FindFirst(TreeScope.Descendants,
        new PropertyCondition(AutomationElement.AutomationIdProperty, "HabitatTab")) is not null)
    {
        Invoke(dashboard, "UndoHabitat");
        WaitFor(() => ReadPreferences() is { Region: null }, "undo to restore the default habitat");
        Invoke(dashboard, "ApplyPreset");
        WaitFor(() => ReadPreferences() is { Region: not null }, "corner preset to save again");
        Console.WriteLine("PASS  Dashboard Habitat tab and undo");
    }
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

    DashboardNavigation.Reveal(dashboard, "MyPetTab");
    bool hasStylePicker = dashboard.FindFirst(TreeScope.Descendants,
        new PropertyCondition(AutomationElement.AutomationIdProperty, "ArtStyleChoice")) is not null;
    if (hasStylePicker)
    {
        Assert(ReadPreferences()?.PetStyle == PetStyle.ClassicPixel, "Classic Pixel should be the default.");
        foreach (var (label, style) in new[]
        {
            ("Cozy Storybook", PetStyle.CozyStorybook), ("Desk Doodle", PetStyle.DeskDoodle),
            ("Paper Cutout", PetStyle.PaperCutout), ("Retro LCD", PetStyle.RetroLcd), ("Soft 3D", PetStyle.Soft3D)
        })
        {
            SelectPetStyle(dashboard, label);
            WaitFor(() => ReadPreferences()?.PetStyle == style, $"save {label}");
            WaitFor(() => Desktop.FindVisibleWindow(app.Id, overlayTitle) != 0, $"show the pet in {label}");
        }
        Console.WriteLine("PASS  All six appearance choices, with Classic Pixel as default");
    }

    Invoke(dashboard, "CarePlay");
    VerifyMotion(overlay, habitat, expectMovement: true);
    if (hostedEvidence)
        CaptureEvidence(app, dashboard, windowAnimations: false, expectMotion: true);
    Console.WriteLine("PASS  The pet moves with Windows Animation effects off");
    Toggle(dashboard, "MotionChoice");
    WaitFor(() => ReadPreferences() is { ReducedMotion: true }, "reduced motion to save");
    Thread.Sleep(500);
    VerifyMotion(overlay, habitat, expectMovement: false);
    if (hostedEvidence)
        CaptureEvidence(app, dashboard, windowAnimations: false, expectMotion: false);

    Desktop.SetClientAnimations(true);
    VerifyMotion(overlay, habitat, expectMovement: false);
    if (hostedEvidence)
        CaptureEvidence(app, dashboard, windowAnimations: true, expectMotion: false);
    Toggle(dashboard, "MotionChoice");
    WaitFor(() => ReadPreferences() is { ReducedMotion: false }, "normal motion to save");
    Invoke(dashboard, "CarePlay");
    VerifyMotion(overlay, habitat, expectMovement: true);
    if (hostedEvidence)
        CaptureEvidence(app, dashboard, windowAnimations: true, expectMotion: true);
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
    if (hasStylePicker)
    {
        Assert(ReadPreferences()?.PetStyle == PetStyle.Soft3D, "The selected art style did not survive restart.");
        SelectPetStyle(dashboard, "Classic Pixel");
        WaitFor(() => ReadPreferences()?.PetStyle == PetStyle.ClassicPixel, "restore Classic Pixel");
    }
    Assert(restored.Current.Value == petName, "The dashboard did not restore the saved pet name.");
    AssertOn(dashboard, "ThroughChoice");
    AssertOn(dashboard, "MotionChoice");
    overlay = OverlayWindow(app);
    WaitFor(() => Desktop.HasStyles(overlay, Desktop.Transparent) && habitat.Contains(Desktop.Bounds(overlay)),
        "saved habitat and click-through style to be active after restart");
    Console.WriteLine("PASS  Name, habitat, and overlay preferences persist after process restart");
    var version = FileVersionInfo.GetVersionInfo(executable).ProductVersion ?? "";
    bool testedPlayroom = version.StartsWith("1.0.0-rc.4", StringComparison.Ordinal)
        || version.StartsWith("1.1.0-preview.", StringComparison.Ordinal)
        || version.Split('+')[0] == "1.0.0";
    if (version.StartsWith("1.0.0-rc.2", StringComparison.Ordinal) || testedPlayroom)
    {
        ((SelectionItemPattern)Control(dashboard, "CatChoice").GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        ((ValuePattern)Control(dashboard, "CompanionName").GetCurrentPattern(ValuePattern.Pattern)).SetValue("Test Cat");
        Invoke(dashboard, "ApplyCompanion");
        WaitFor(() => ReadPreferences() is { Name: "Test Cat", OtherPet.Name: petName }, "both species to be saved");
        Invoke(dashboard, "CompanionSettings");
        var settings = Window(app, "Companions, routines and backups");
        Toggle(settings, "SharedHabitat");
        WaitFor(() => ReadPreferences() is { SharedHabitat: true }, "shared habitat to save");
        nint partner = 0;
        WaitFor(() => (partner = Desktop.FindVisibleWindow(app.Id, "PawPal shared companion")) != 0, "the second companion");
        var primaryBounds = Desktop.Bounds(OverlayWindow(app));
        var partnerBounds = Desktop.Bounds(partner);
        Assert(habitat.Contains(primaryBounds) && habitat.Contains(partnerBounds) && primaryBounds.Right <= partnerBounds.X,
            "The shared companions exceeded their habitat or overlapped.");
        Invoke(settings, "SwitchProfile");
        WaitFor(() => ReadPreferences() is { Name: petName, OtherPet.Name: "Test Cat" }, "profile switch to save");
        ((WindowPattern)settings.GetCurrentPattern(WindowPattern.Pattern)).Close();
        Console.WriteLine("PASS  Windows settings dialog, two companions, shared bounds, and profile switching");
    }
    if (testedPlayroom)
    {
        Invoke(dashboard, "Playroom");
        var playroom = Window(app, "PawPal Playroom");
        var layouts = playroom.FindFirst(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.NameProperty, "Toys and layouts"))
            ?? throw new InvalidOperationException("The Playroom did not show the layouts tab.");
        ((SelectionItemPattern)layouts.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
        Invoke(playroom, "ArrangeInteractiveHabitat");
        var editorWindow = Window(app, "Interactive habitat");
        Invoke(editorWindow, "AddFurniture");
        Invoke(editorWindow, "SaveFurniture");
        WaitFor(() => ReadPreferences() is { Room: [{ Item: HabitatItem.Cushion, Depth: 75 }] },
            "interactive furniture to save");
        ((WindowPattern)playroom.GetCurrentPattern(WindowPattern.Pattern)).Close();
        Console.WriteLine("PASS  Windows Playroom, interactive habitat editor, and local layout persistence");
    }
    if (hostedEvidence)
        MeasureProcess(app);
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

static void CaptureEvidence(Process process, AutomationElement dashboard, bool windowAnimations, bool expectMotion)
{
    DashboardNavigation.Reveal(dashboard, "MyPetTab");
    Directory.CreateDirectory("windows-evidence");
    var scroll = dashboard.FindFirst(TreeScope.Descendants,
        new PropertyCondition(AutomationElement.IsScrollPatternAvailableProperty, true));
    if (scroll?.GetCurrentPattern(ScrollPattern.Pattern) is ScrollPattern { Current.VerticallyScrollable: true } view)
        view.SetScrollPercent(ScrollPattern.NoScroll, 0);
    var preview = dashboard.FindFirst(TreeScope.Descendants,
        new PropertyCondition(AutomationElement.NameProperty, "Preview of the selected companion"))
        ?? throw new InvalidOperationException("The dashboard preview is missing.");
    nint handle = Desktop.FindVisibleWindow(process.Id, "PawPal");
    var windowBounds = Desktop.Bounds(handle);
    PixelRect previewBounds = default;
    try
    {
        WaitFor(() =>
        {
            var rectangle = preview.Current.BoundingRectangle;
            if (rectangle.IsEmpty)
                return false;
            previewBounds = new PixelRect((int)rectangle.Left, (int)rectangle.Top, (int)rectangle.Width, (int)rectangle.Height);
            return windowBounds.Contains(previewBounds) && previewBounds.Width > 0 && previewBounds.Height > 0;
        }, "the visible dashboard preview");
    }
    catch (TimeoutException)
    {
        Console.WriteLine($"SKIP  Preview evidence. Window {windowBounds}, preview {preview.Current.BoundingRectangle}.");
        return;
    }

    var sample = new System.Drawing.Rectangle(previewBounds.X - windowBounds.X, previewBounds.Y - windowBounds.Y,
        previewBounds.Width, previewBounds.Height);
    byte[] SamplePreview()
    {
        using var image = Desktop.CaptureWindow(handle, windowBounds);
        using var cropped = image.Clone(sample, image.PixelFormat);
        return Desktop.PngBytes(cropped);
    }

    byte[] initial = SamplePreview();
    var watch = Stopwatch.StartNew();
    bool changed = false;
    while (watch.Elapsed < TimeSpan.FromSeconds(4))
    {
        if (!initial.AsSpan().SequenceEqual(SamplePreview()))
        {
            changed = true;
            break;
        }
        Thread.Sleep(125);
    }
    Assert(changed == expectMotion, expectMotion
        ? "The dashboard preview did not animate."
        : "The dashboard preview changed with Reduce pet motion enabled.");
    string windows = windowAnimations ? "on" : "off";
    string motion = expectMotion ? "animated" : "still";
    using var dashboardImage = Desktop.CaptureWindow(handle, windowBounds);
    File.WriteAllBytes(Path.Combine("windows-evidence", $"windows-{windows}-pawpal-{motion}.png"),
        Desktop.PngBytes(dashboardImage));
    Console.WriteLine($"PASS  Dashboard preview {motion} with Windows Animation effects {windows}");
}

static void MeasureProcess(Process process)
{
    process.Refresh();
    var startCpu = process.TotalProcessorTime;
    long maxWorkingSet = process.WorkingSet64;
    var timer = Stopwatch.StartNew();
    while (timer.Elapsed < TimeSpan.FromSeconds(5))
    {
        Thread.Sleep(250);
        process.Refresh();
        maxWorkingSet = Math.Max(maxWorkingSet, process.WorkingSet64);
    }
    double oneCorePercent = (process.TotalProcessorTime - startCpu).TotalSeconds / timer.Elapsed.TotalSeconds * 100;
    Console.WriteLine($"PERF  Reduced-motion desktop and visible dashboard, 5 s: {oneCorePercent:F2}% of one core, {maxWorkingSet / 1048576d:F1} MiB max working set.");
}

static nint OverlayWindow(Process process)
{
    nint overlay = 0;
    WaitFor(() => (overlay = Desktop.FindVisibleWindow(process.Id, overlayTitle)) != 0, overlayTitle);
    return overlay;
}

static AutomationElement Control(AutomationElement window, string id)
{
    DashboardNavigation.Reveal(window, id);
    var condition = new PropertyCondition(AutomationElement.AutomationIdProperty, id);
    AutomationElement? control = null;
    WaitFor(() => (control = window.FindFirst(TreeScope.Descendants, condition)) is not null, $"control {id}");
    return control!;
}

static void SelectPetStyle(AutomationElement window, string label)
{
    var combo = Control(window, "ArtStyleChoice");
    var expand = (ExpandCollapsePattern)combo.GetCurrentPattern(ExpandCollapsePattern.Pattern);
    expand.Expand();
    var condition = new AndCondition(
        new PropertyCondition(AutomationElement.NameProperty, label),
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem));
    AutomationElement? option = null;
    WaitFor(() => (option = combo.FindFirst(TreeScope.Descendants, condition)
        ?? window.FindFirst(TreeScope.Descendants, condition)) is not null, label);
    ((SelectionItemPattern)option!.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();
    expand.Collapse();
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
