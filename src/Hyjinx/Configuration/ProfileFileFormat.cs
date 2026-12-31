using Hyjinx.HLE.Utilities;
using System.IO;

namespace Hyjinx.Ava.Configuration;

/// <summary>
/// Describes the profile configuration options.
/// </summary>
internal class ProfileFileFormat
{
    /// <summary>
    /// The current version of the file format.
    /// </summary>
    public const int CurrentVersion = 1;

    /// <summary>
    /// The version of the file format.
    /// </summary>
    public int Version { get; set; } = CurrentVersion;

    /// <summary>
    /// The input options.
    /// </summary>
    public InputOptions InputOptions { get; set; } = new();

    /// <summary>
    /// Reads the configuration file from disk.
    /// </summary>
    /// <param name="fileName">The name of the file.</param>
    /// <returns>The configuration settings.</returns>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    public static ProfileFileFormat Read(string fileName)
    {
        if (!File.Exists(fileName))
        {
            throw new FileNotFoundException("The file does not exist.", fileName);
        }

        return JsonHelper.DeserializeFromFile(fileName, ProfileFileFormatSettings.SerializerContext.ProfileFileFormat);
    }

    /// <summary>
    /// Save a configuration file to disk
    /// </summary>
    /// <param name="path">The path to the JSON configuration file</param>
    public void Save(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        JsonHelper.SerializeToFile(path, this, ProfileFileFormatSettings.SerializerContext.ProfileFileFormat);
    }
}