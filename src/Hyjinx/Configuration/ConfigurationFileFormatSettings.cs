using Hyjinx.HLE.Utilities;
using System.Text.Json.Serialization;

namespace Hyjinx.Ava.Configuration;

internal static partial class ConfigurationFileFormatSettings
{
    public static readonly ConfigurationJsonSerializerContext SerializerContext = new(JsonHelper.GetDefaultSerializerOptions());

    [JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true)]
    [JsonSerializable(typeof(ConfigurationFileFormat))]
    public partial class ConfigurationJsonSerializerContext : JsonSerializerContext
    {
    }
}