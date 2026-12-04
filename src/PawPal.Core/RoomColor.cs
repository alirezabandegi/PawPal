// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Serialization;

namespace PawPal.Core;

[JsonConverter(typeof(JsonStringEnumConverter<RoomColor>))]
public enum RoomColor
{
    Original,
    Lavender,
    Mint,
    Amber
}
