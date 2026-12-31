namespace Hyjinx.Ava.Configuration;

/// <summary>
/// A mechanism capable of managing which configuration profile has been applied.
/// </summary>
internal interface IProfileConfigurationManager
{
    /// <summary>
    /// Applys the profile configuration (if present).
    /// </summary>
    /// <param name="profileName">The name of the profile being loaded.</param>
    /// <exception cref="System.InvalidOperationException">A profile configuration is already applied.</exception>
    void ApplyProfileConfig(string profileName);

    /// <summary>
    /// Clears the applied profile configuration.
    /// </summary>
    /// <remarks>This method will have no effect if a configuration has not already been applied.</remarks>
    void ClearProfileConfig();
}