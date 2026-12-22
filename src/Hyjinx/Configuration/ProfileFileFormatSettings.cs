using Hyjinx.HLE.Utilities;
using System.Text.Json.Serialization;

namespace Hyjinx.Ava.Configuration;

internal static partial class ProfileFileFormatSettings
{
    public static readonly ProfileJsonSerializerContext SerializerContext = new(JsonHelper.GetDefaultSerializerOptions());

    [JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
    [JsonSerializable(typeof(ProfileFileFormat))]
    public partial class ProfileJsonSerializerContext : JsonSerializerContext
    {
    }
}