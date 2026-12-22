using Hyjinx.Ava.Configuration;
using Hyjinx.Extensions.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace Hyjinx.Ava.Modules;

/// <summary>
/// A module for initializing the profile infrastructure.
/// </summary>
internal class ProfileModule : IModule
{
    [ExcludeFromCodeCoverage]
    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<ISupportInitialization, ProfileConfigurationMonitor>();
    }

    /// <summary>
    /// A mechanism which monitors for the profile name being modified to swap the active profile configuration.
    /// </summary>
    internal class ProfileConfigurationMonitor : ISupportInitialization, IDisposable
    {
        private readonly ILogger<ProfileConfigurationMonitor> logger;
        private readonly IOptionsMonitor<ConfigurationFileFormat> options;
        private readonly IProfileConfigurationManager manager;

        private readonly IDisposable? onOptionsChangedSubscription;

        private string? activeProfile;

        public ProfileConfigurationMonitor(ILogger<ProfileConfigurationMonitor> logger, IOptionsMonitor<ConfigurationFileFormat> options, IProfileConfigurationManager manager)
        {
            this.logger = logger;
            this.options = options;
            this.manager = manager;

            onOptionsChangedSubscription = options.OnChange(LoadProfile);
        }

        ~ProfileConfigurationMonitor()
        {
            Dispose(false);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                onOptionsChangedSubscription?.Dispose();
            }
        }

        public void Initialize()
        {
            LoadProfile(options.CurrentValue);
        }

        private void LoadProfile(ConfigurationFileFormat config)
        {
            var profileName = config.ProfileName;

            try
            {
                if (string.IsNullOrWhiteSpace(profileName))
                {
                    manager.ClearProfileConfig();
                }
                else if (!string.Equals(profileName, activeProfile, StringComparison.CurrentCulture))
                {
                    try
                    {
                        manager.ClearProfileConfig();
                        manager.ApplyProfileConfig(profileName);
                    }
                    catch (FileNotFoundException)
                    {
                        logger.LogWarning("The profile '{ProfileName}' could not be found.", profileName);
                    }
                }
            }
            finally
            {
                activeProfile = profileName;
            }
        }
    }
}