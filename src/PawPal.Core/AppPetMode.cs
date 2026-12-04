// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Serialization;

namespace PawPal.Core;

[JsonConverter(typeof(JsonStringEnumConverter<AppPetMode>))]
public enum AppPetMode
{
    Hide,
    Still,
    Mute,
    Habitat
}
