// SPDX-License-Identifier: Apache-2.0
using PawPal.Core;

namespace PawPal.Engine;

public enum CareAction { Feed, Play, Talk, Nap }
public enum Mood { Happy, Hungry, Bored, Sleepy, Thirsty }

public static class Care
{
    public static CareState Advance(CareState state, DateTimeOffset now)
    {
        if (state.UpdatedAt == default || now < state.UpdatedAt)
            return state with { UpdatedAt = now };

        double minutes = Math.Min((now - state.UpdatedAt).TotalMinutes, 12 * 60);
        return state with
        {
            UpdatedAt = now,
            Hydration = Math.Max(0, state.Hydration - minutes * 0.28),
            Fullness = Math.Max(0, state.Fullness - minutes * 0.22),
            Fun = Math.Max(0, state.Fun - minutes * (state.Temperament == Temperament.Playful ? 0.31 : 0.25)),
            Energy = Math.Max(0, state.Energy - minutes * (state.Temperament == Temperament.Gentle ? 0.16 : 0.20))
        };
    }

    public static Mood GetMood(CareState state)
    {
        if (state.Hydration < 35 && state.Hydration < Math.Min(state.Fullness, Math.Min(state.Fun, state.Energy)))
            return Mood.Thirsty;
        if (state.Fullness < 35 && state.Fullness <= Math.Min(state.Fun, state.Energy))
            return Mood.Hungry;
        if (state.Energy < 35 && state.Energy <= state.Fun)
            return Mood.Sleepy;
        return state.Fun < 35 ? Mood.Bored : Mood.Happy;
    }

    public static string Describe(CareState state) => GetMood(state) switch
    {
        Mood.Thirsty => "I could use a drink.",
        Mood.Hungry => "I’m hungry. Is it time to eat?",
        Mood.Bored => "Want to play with me?",
        Mood.Sleepy => "Can we take a little nap?",
        _ => state.Temperament switch
        {
            Temperament.Gentle => "I like spending quiet time with you.",
            Temperament.Playful => "I’m ready for another game!",
            _ => "I wonder what’s in that corner."
        }
    };

    public static (CareState State, string Reply) Interact(CareState state, CareAction action, DateTimeOffset now)
    {
        state = Advance(state, now);
        var result = action switch
        {
            CareAction.Feed => (state with { Fullness = Math.Min(100, state.Fullness + 35) },
                state.Fullness >= 95 ? "I’m all full, thank you!" : "That was delicious!"),
            CareAction.Play when state.Energy < 15 => (state, "I need a nap first."),
            CareAction.Play => (state with { Fun = Math.Min(100, state.Fun + 35), Energy = Math.Max(0, state.Energy - 10) },
                "That was fun!"),
            CareAction.Talk => (state with { Fun = Math.Min(100, state.Fun + 8) }, Conversation(state, now)),
            CareAction.Nap => (state with { Energy = Math.Min(100, state.Energy + 32) },
                "A little rest sounds lovely."),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        if (action == CareAction.Play && state.Energy < 15)
            return result;

        var moment = action switch
        {
            CareAction.Feed => CareMoment.Fed,
            CareAction.Play => CareMoment.Played,
            CareAction.Talk => CareMoment.Talked,
            CareAction.Nap => CareMoment.Napped,
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };
        int bond = Math.Min(9999, state.Bond + (state.Favorite == moment ? 2 : 1));
        string reply = state.Bond < 10 && bond >= 10 ? "Will you be my best friend?" : result.Item2;
        return (result.Item1 with
        {
            Bond = bond,
            Journal = [new(now, moment), ..state.Journal.Take(11)]
        }, reply);
    }

    private static string Conversation(CareState state, DateTimeOffset now)
    {
        if (state.AdoptedAt != default && now.Year > state.AdoptedAt.Year
            && now.Month == state.AdoptedAt.Month && now.Day == state.AdoptedAt.Day)
            return "It’s our adoption anniversary. I’m glad we found each other.";
        if (GetMood(state) != Mood.Happy || state.Bond < 5)
            return Describe(state);
        return (state.Temperament, state.Bond % 3) switch
        {
            (Temperament.Playful, 0) => "Ready for a game? I’ll race you to the corner.",
            (Temperament.Gentle, 1) => "I’m happy to sit here while you work.",
            (Temperament.Curious, 2) => "I know every corner of this place now.",
            (_, 0) => "It’s good to see you again.",
            (_, 1) => "This little corner feels like home.",
            _ => "I’m glad you stopped by."
        };
    }
}
