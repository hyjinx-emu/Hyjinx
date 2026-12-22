using Hyjinx.Ava.Configuration;
using Hyjinx.Ava.Localization;
using Hyjinx.Common.Configuration;
using Hyjinx.Common.Configuration.Hid;
using Hyjinx.Common.Configuration.Hid.Keyboard;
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
        services.AddSingleton<ISupportInitialization, ProfileManager>();
    }

    /// <summary>
    /// A mechanism which manages the profile name in use by the application.
    /// </summary>
    internal class ProfileManager : ISupportInitialization, IDisposable
    {
        private readonly ILogger<ProfileManager> logger;
        private readonly IOptionsMonitor<ConfigurationFileFormat> options;
        private readonly IProfileConfigurationManager manager;

        private IDisposable? onOptionsChangedSubscription;
        private string? activeProfile;

        public ProfileManager(ILogger<ProfileManager> logger, IOptionsMonitor<ConfigurationFileFormat> options, IProfileConfigurationManager manager)
        {
            this.logger = logger;
            this.options = options;
            this.manager = manager;
        }

        ~ProfileManager()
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
            onOptionsChangedSubscription = options.OnChange(LoadProfile);
        }

        private void LoadProfile(ConfigurationFileFormat config)
        {
            var profileName = config.ProfileName;

            if (string.IsNullOrWhiteSpace(profileName))
            {
                LoadDefaultProfile();
            }
            else if (!string.Equals(profileName, activeProfile, StringComparison.CurrentCulture))
            {
                LoadCustomProfile(profileName);
            }
        }

        private void LoadDefaultProfile()
        {
            var defaultProfileName = LocaleManager.Instance[LocaleKeys.ControllerSettingsProfileDefault];
            if (string.Equals(defaultProfileName, activeProfile, StringComparison.CurrentCulture))
            {
                // The default profile is already active.
                return;
            }

            var defaultProfileFileName = AppDataManager.GetProfileConfigPath(defaultProfileName);
            if (!File.Exists(defaultProfileFileName))
            {
                CreateDefaultProfileConfiguration(defaultProfileFileName);
            }

            LoadProfileCore(defaultProfileName);
        }

        private void CreateDefaultProfileConfiguration(string fileName)
        {
            var keyboard = StandardKeyboardInputConfig.CreateDefault();

            keyboard.Id = "0";
            keyboard.PlayerIndex = PlayerIndex.Player1;

            var layout = new ProfileFileFormat
            {
                InputOptions = new InputOptions
                {
                    KeyboardBindings = [keyboard]
                }
            };

            layout.Save(fileName);
        }

        private void LoadCustomProfile(string profileName)
        {
            try
            {
                LoadProfileCore(profileName);
            }
            catch (FileNotFoundException)
            {
                logger.LogWarning("The profile '{ProfileName}' could not be found, using the default profile instead.", profileName);

                LoadDefaultProfile();
            }
        }

        private void LoadProfileCore(string profileName)
        {
            manager.ClearProfileConfig();

            manager.ApplyProfileConfig(profileName);
            logger.LogInformation("Loaded '{ProfileName}'", profileName);

            activeProfile = profileName;
        }
    }
}