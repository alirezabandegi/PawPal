// SPDX-License-Identifier: Apache-2.0
using System;
using System.Collections.Generic;
using System.Linq;
using PawPal.Core;

namespace PawPal.Engine;

public static class PlayroomActivities
{
    private static readonly string[] Treasures = new string[8] { "Button", "Maple leaf", "Bottle cap", "Pebble", "Paper star", "Shell", "Ribbon", "Acorn" };

    public static PlayroomProgress Deliver(PlayroomProgress progress, DateOnly localDay)
    {
        if (localDay <= progress.LastDelivery || progress.Treasures.Length == Treasures.Length)
        {
            return progress;
        }
        string[] available = Treasures.Where(item => !progress.Treasures.Contains(item, StringComparer.Ordinal)).ToArray();
        if (available.Length == 0)
            return progress;

        return progress with
        {
            LastDelivery = localDay,
            Treasures = [.. progress.Treasures, available[localDay.DayNumber % available.Length]]
        };
    }

    public static PlayroomProgress Reward(PlayroomProgress progress, PlayroomGame game)
    {
        return game switch
        {
            PlayroomGame.TrickTraining => progress with
            {
                Lessons = Bump(progress.Lessons)
            },
            PlayroomGame.TreatPuzzle => progress with
            {
                Puzzles = Bump(progress.Puzzles)
            },
            PlayroomGame.ObstacleCourse => progress with
            {
                Courses = Bump(progress.Courses)
            },
            PlayroomGame.Teamwork => progress with
            {
                Teamwork = Bump(progress.Teamwork)
            },
            PlayroomGame.ClickerTraining => progress with
            {
                Clicker = Bump(progress.Clicker)
            },
            _ => progress,
        };
    }

    private static int Bump(int number)
    {
        return Math.Min(9999, number + 1);
    }
}
