using Hyjinx.Ava.Configuration;
using Hyjinx.Extensions.Abstractions;
using Hyjinx.Graphics.Gpu;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;

namespace Hyjinx.Ava.Modules;

internal class GraphicsModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<ISupportInitialization, GraphicsInitializer>();
    }

    private class GraphicsInitializer : ISupportInitialization, IDisposable
    {
        private readonly IOptionsMonitor<ConfigurationFileFormat> options;
        private readonly IDisposable? onOptionsChangedSubscription;

        public GraphicsInitializer(IOptionsMonitor<ConfigurationFileFormat> options)
        {
            this.options = options;
            onOptionsChangedSubscription = options.OnChange(UpdateGraphicsConfig);
        }

        ~GraphicsInitializer()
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
            UpdateGraphicsConfig(options.CurrentValue);
        }

        private void UpdateGraphicsConfig(ConfigurationFileFormat config)
        {
            GraphicsConfig.ResScale = config.ResScale == -1 ? config.ResScaleCustom : config.ResScale;
            GraphicsConfig.MaxAnisotropy = config.MaxAnisotropy;
            GraphicsConfig.ShadersDumpPath = config.GraphicsShadersDumpPath;
            GraphicsConfig.EnableShaderCache = config.EnableShaderCache;
            GraphicsConfig.EnableTextureRecompression = config.EnableTextureRecompression;
            GraphicsConfig.EnableMacroHLE = config.EnableMacroHLE;
        }
    }
}