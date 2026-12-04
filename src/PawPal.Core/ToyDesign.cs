// SPDX-License-Identifier: Apache-2.0
using System;

namespace PawPal.Core;

public sealed record ToyDesign(ToyShape Shape = ToyShape.Ball, ToyMotion Motion = ToyMotion.Roll, RoomColor Color = RoomColor.Mint)
{
    public bool IsValid()
    {
        if (Enum.IsDefined(Shape) && Enum.IsDefined(Motion))
        {
            return Enum.IsDefined(Color);
        }
        return false;
    }
}
