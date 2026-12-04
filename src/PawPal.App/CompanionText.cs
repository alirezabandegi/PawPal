// SPDX-License-Identifier: Apache-2.0
using System.Globalization;
using PawPal.Core;
using PawPal.Engine;

namespace PawPal;

internal static class CompanionText
{
    private static bool Finnish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "fi";

    public static string MoodLabel(Mood mood) => Finnish ? mood switch
    {
        Mood.Happy => "Iloinen",
        Mood.Thirsty => "Janoinen",
        Mood.Hungry => "Nälkäinen",
        Mood.Bored => "Tylsistynyt",
        Mood.Sleepy => "Uninen",
        _ => mood.ToString()
    } : mood.ToString();

    public static string Meters(CareState state) => Finnish
        ? $"Kylläisyys {state.Fullness:0} %  ·  Hauskuus {state.Fun:0} %  ·  Energia {state.Energy:0} %"
        : $"Fullness {state.Fullness:0}%  ·  Fun {state.Fun:0}%  ·  Energy {state.Energy:0}%";
}
