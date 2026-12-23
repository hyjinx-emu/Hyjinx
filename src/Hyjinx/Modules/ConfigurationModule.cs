using Hyjinx.Ava.Configuration;
using Hyjinx.Ava.Configuration.UI;
using Hyjinx.Common.Configuration;
using Hyjinx.Common.Configuration.Hid;
using Hyjinx.Extensions.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;

namespace Hyjinx.Ava.Modules;

/// <summary>
/// A module for initializing the configuration infrastructure.
/// </summary>
internal class ConfigurationModule : IModule
{
    /// <summary>
    /// The configuration manager in use.
    /// </summary>
    [ExcludeFromCodeCoverage]
    private static ApplicationConfigurationManager ConfigurationManager { get; } = new();

    [ExcludeFromCodeCoverage]
    public void RegisterServices(IServiceCollection services)
    {
        // Add the user configuration settings.
        ConfigurationManager.ApplyUserConfig();

        services.AddSingleton<IGameConfigurationManager>(ConfigurationManager);
        services.AddSingleton<IProfileConfigurationManager>(ConfigurationManager);

        // Attach the configuration and bind the object.
        var config = ConfigurationManager.GetConfiguration();
        services.AddSingleton(config);
        services.AddOptions<ConfigurationFileFormat>().Bind(config);

        // Register all the options types.
        services.AddOptions<GuiColumns>().Bind(config.GetSection(nameof(ConfigurationFileFormat.GuiColumns)));
        services.AddOptions<ColumnSort>().Bind(config.GetSection(nameof(ConfigurationFileFormat.ColumnSort)));
        services.AddOptions<ShownFileTypes>().Bind(config.GetSection(nameof(ConfigurationFileFormat.ShownFileTypes)));
        services.AddOptions<WindowStartup>().Bind(config.GetSection(nameof(ConfigurationFileFormat.WindowStartup)));
        services.AddOptions<KeyboardHotkeys>().Bind(config.GetSection(nameof(ConfigurationFileFormat.Hotkeys)));
        services.AddOptions<InputOptions>().Bind(config.GetSection(nameof(ProfileFileFormat.InputOptions)));

        services.AddTransient<ISupportInitialization, LegacyConfigurationStateInitializer>();
    }

    /// <summary>
    /// A mechanism to initialize the legacy configuration state object.
    /// </summary>
    /// <param name="opts">The configuration file options.</param>
    internal class LegacyConfigurationStateInitializer(IOptionsMonitor<ConfigurationFileFormat> opts) : ISupportInitialization, IDisposable
    {
        private IDisposable? onOptionsChangedSubscription;

        ~LegacyConfigurationStateInitializer()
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
            ConfigurationState.Instance.Initialize(opts);

            onOptionsChangedSubscription = opts.OnChange(OnOptionsChanged);
        }

        private void OnOptionsChanged(ConfigurationFileFormat _)
        {
            ConfigurationState.Instance.Reload();
        }
    }

    /// <summary>
    /// A manager for handling application configuration files being applied during execution.
    /// </summary>
    internal sealed class ApplicationConfigurationManager : IProfileConfigurationManager, IGameConfigurationManager, IDisposable
    {
        private readonly ConfigurationManager _configManager;

        private string? _currentProfileConfig;
        private string? _currentGameConfig;

        public ApplicationConfigurationManager() : this(new()) { }

        public ApplicationConfigurationManager(ConfigurationManager configManager)
        {
            _configManager = configManager;
        }

        ~ApplicationConfigurationManager()
        {
            Dispose(false);
        }

        public void ApplyGameConfig(string applicationId)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);

            GuardGameConfigMustNotAlreadyBeActive();

            string gameConfigFile = AppDataManager.GetGameConfigPath(applicationId);
            if (File.Exists(gameConfigFile))
            {
                _configManager.AddJsonFile(gameConfigFile, false, true);
                _currentGameConfig = gameConfigFile;
            }
        }

        private void GuardGameConfigMustNotAlreadyBeActive()
        {
            if (_currentGameConfig != null)
            {
                throw new InvalidOperationException("The game configuration has already been set.");
            }
        }

        public void ApplyUserConfig(bool autoCreate = true)
        {
            string userConfigFile = AppDataManager.GetUserConfigPath();
            if (!File.Exists(userConfigFile))
            {
                if (!autoCreate)
                {
                    throw new FileNotFoundException($"The user config file '{userConfigFile}' does not exist.", userConfigFile);
                }

                new ConfigurationFileFormat().Save(userConfigFile);
            }

            _configManager.AddJsonFile(userConfigFile, false, true);
        }

        public void ClearGameConfig()
        {
            if (string.IsNullOrEmpty(_currentGameConfig))
            {
                return;
            }

            var current = new FileInfo(_currentGameConfig);
            var existing = _configManager.Sources.OfType<JsonConfigurationSource>().SingleOrDefault(o =>
                string.Equals(o.Path, current.Name, StringComparison.CurrentCultureIgnoreCase) &&
                string.Equals(Path.TrimEndingDirectorySeparator(((PhysicalFileProvider)o.FileProvider!)?.Root!), current.Directory!.FullName, StringComparison.CurrentCultureIgnoreCase));

            if (existing != null)
            {
                _configManager.Sources.Remove(existing);
                _currentGameConfig = null;
            }
        }

        public void ApplyProfileConfig(string profileName)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(profileName);

            GuardProfileConfigMustNotAlreadyBeActive();

            string profileConfigName = AppDataManager.GetProfileConfigPath(profileName);
            if (!File.Exists(profileConfigName))
            {
                throw new FileNotFoundException($"The profile config file '{profileConfigName}' does not exist.", profileConfigName);
            }

            _configManager.AddJsonFile(profileConfigName, false, true);
            _currentProfileConfig = profileConfigName;
        }

        private void GuardProfileConfigMustNotAlreadyBeActive()
        {
            if (_currentProfileConfig != null)
            {
                throw new InvalidOperationException("The profile configuration has already been set.");
            }
        }

        public void ClearProfileConfig()
        {
            if (string.IsNullOrEmpty(_currentProfileConfig))
            {
                return;
            }

            var current = new FileInfo(_currentProfileConfig);
            var existing = _configManager.Sources.OfType<JsonConfigurationSource>().SingleOrDefault(o =>
                string.Equals(o.Path, current.Name, StringComparison.CurrentCultureIgnoreCase) &&
                string.Equals(Path.TrimEndingDirectorySeparator(((PhysicalFileProvider)o.FileProvider!)?.Root!), current.Directory!.FullName, StringComparison.CurrentCultureIgnoreCase));

            if (existing != null)
            {
                _configManager.Sources.Remove(existing);
                _currentProfileConfig = null;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private void Dispose(bool disposing)
        {
            if (disposing)
            {
                _configManager.Dispose();
                _currentGameConfig = null;
            }
        }

        public IConfiguration GetConfiguration()
        {
            return _configManager;
        }
    }
}