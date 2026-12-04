// SPDX-License-Identifier: Apache-2.0
using System;
using System.Linq;

namespace PawPal.Core;

public sealed record AppPetRule(string Process, AppPetMode Mode, string Habitat = "")
{
    public bool IsValid()
    {
        if (TextRules.IsValid(Process, 64) && Process.Length != 0 && Process.All(delegate(char character)
        {
            bool flag = char.IsLetterOrDigit(character);
            if (!flag)
            {
                bool flag2 = ((character == '-' || character == '.' || character == '_') ? true : false);
                flag = flag2;
            }
            return flag;
        }) && Enum.IsDefined(Mode) && TextRules.IsValid(Habitat, 24))
        {
            if (Mode == AppPetMode.Habitat)
            {
                return Habitat.Length != 0;
            }
            return true;
        }
        return false;
    }
}
