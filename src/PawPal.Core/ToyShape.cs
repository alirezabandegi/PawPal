// SPDX-License-Identifier: Apache-2.0
using System.Text.Json.Serialization;

namespace PawPal.Core;

[JsonConverter(typeof(JsonStringEnumConverter<ToyShape>))]
public enum ToyShape
{
    Ball,
    Yarn,
    Feather
}
