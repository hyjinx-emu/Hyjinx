using Hyjinx.Ava.Configuration;
using Hyjinx.Extensions.Abstractions;
using Hyjinx.Graphics.Nvapi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;

namespace Hyjinx.Ava.Modules;

/// <summary>
/// A module which initializes the NVAPI driver.
/// </summary>
internal class NvapiModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddTransient<ISupportInitialization, NvapiInitializer>();
    }

    /// <summary>
    /// A mechanism to initialize the NVAPI driver.
    /// </summary>
    private sealed class NvapiInitializer : ISupportInitialization, IDisposable
    {
        private readonly IOptionsMonitor<ConfigurationFileFormat> options;
        private readonly IDisposable? onOptionsChangedSubscription;

        public NvapiInitializer(IOptionsMonitor<ConfigurationFileFormat> options)
        {
            this.options = options;
            onOptionsChangedSubscription = options.OnChange(OnOptionsChanged);
        }

        ~NvapiInitializer()
        {
            Dispose(false);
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
                onOptionsChangedSubscription?.Dispose();
            }
        }

        public void Initialize()
        {
            // Enable OGL multithreading on the driver, and some other flags.
            var oglThreading = IsOglThreadingEnabled(options.CurrentValue);
            DriverUtilities.InitDriverConfig(oglThreading);
        }

        private void OnOptionsChanged(ConfigurationFileFormat config)
        {
            // Toggle OGL multithreading on the driver when the configuration changes.
            var oglThreading = IsOglThreadingEnabled(config);
            DriverUtilities.ToggleOGLThreading(oglThreading);
        }

        private static bool IsOglThreadingEnabled(ConfigurationFileFormat config)
        {
            return config.BackendThreading == BackendThreading.Off;
        }
    }
}