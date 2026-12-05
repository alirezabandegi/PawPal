// SPDX-License-Identifier: Apache-2.0
using System.Windows.Automation;

namespace PawPal.UITests;

internal static class DashboardNavigation
{
    internal static void Reveal(AutomationElement window, string target)
    {
        string? tab = target switch
        {
            "CatChoice" or "DogChoice" or "CompanionName" or "ApplyCompanion"
                or "ArtStyleChoice" or "CareFeed" or "CarePlay" or "MyPetTab" => "MyPetTab",
            "Habitat display" or "ApplyPreset" or "EditHabitat" or "UndoHabitat"
                or "ArrangeFurniture" => "HabitatTab",
            "SizeChoice" or "MotionChoice" or "ThroughChoice" or "CompanionSettings" or "WindowsSettings" => "SettingsTab",
            "Playroom" => "PlayroomTab",
            _ => null
        };
        if (tab is null || Find(window, tab) is not { } item)
            return;
        var selection = (SelectionItemPattern)item.GetCurrentPattern(SelectionItemPattern.Pattern);
        if (!selection.Current.IsSelected)
            selection.Select();

        if (target is "CatChoice" or "DogChoice" or "CompanionName" or "ApplyCompanion")
        {
            var profile = Find(window, "CompanionProfile");
            if (profile?.GetCurrentPattern(ExpandCollapsePattern.Pattern) is ExpandCollapsePattern expand
                && expand.Current.ExpandCollapseState == ExpandCollapseState.Collapsed)
                expand.Expand();
        }
    }

    private static AutomationElement? Find(AutomationElement window, string id) =>
        window.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id));
}
