// SPDX-License-Identifier: Apache-2.0
using System;

namespace PawPal.Core;

public sealed record DatedLetter(DateOnly OpensOn, string Text)
{
    public bool IsValid()
    {
        if (TextRules.IsValid(Text, 160))
        {
            return Text.Length != 0;
        }
        return false;
    }
}
