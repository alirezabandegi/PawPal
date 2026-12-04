// SPDX-License-Identifier: Apache-2.0
using System;

namespace PawPal.Engine;

public sealed class PlayroomRound
{
    private int step;

    private readonly int hidden;

    public PlayroomGame Game { get; }

    public bool Finished { get; private set; }

    public bool Won { get; private set; }

    public int Step => step;

    public int Hidden => hidden;

    public PlayroomRound(PlayroomGame game, Random random)
    {
        Game = game;
        hidden = random.Next(3);
    }

    public bool TryMove(int move)
    {
        bool flag = Finished;
        if (!flag)
        {
            bool flag2 = ((move < 0 || move > 2) ? true : false);
            flag = flag2;
        }
        if (flag)
        {
            return false;
        }
        PlayroomGame game = Game;
        flag = (uint)game <= 1u;
        int num = (flag ? hidden : step);
        bool flag3 = move == num;
        if (flag3)
        {
            step++;
        }
        game = Game;
        flag = (uint)game <= 1u;
        Finished = flag || step == 3;
        Won = Finished && flag3;
        return flag3;
    }

    public bool TryClick(TimeSpan elapsed)
    {
        if (Finished || Game != PlayroomGame.ClickerTraining)
        {
            return false;
        }
        int num;
        if (elapsed >= TimeSpan.FromMilliseconds(850L))
        {
            num = ((elapsed <= TimeSpan.FromMilliseconds(1850L)) ? 1 : 0);
            if (num != 0)
            {
                step++;
            }
        }
        else
        {
            num = 0;
        }
        bool finished = (Won = step == 3);
        Finished = finished;
        return (byte)num != 0;
    }
}
