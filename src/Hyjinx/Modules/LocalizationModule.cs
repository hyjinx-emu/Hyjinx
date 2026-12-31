using Hyjinx.Ava.Configuration;
using Hyjinx.Ava.Localization;
using Hyjinx.Extensions.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Hyjinx.Ava.Modules;

internal class LocalizationModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddTransient<ISupportInitialization, LocaleManagerInitializer>();
    }

    private class LocaleManagerInitializer(IOptionsMonitor<ConfigurationFileFormat> options) : ISupportInitialization
    {
        public void Initialize()
        {
            LocaleManager.Instance.LoadLanguage(options.CurrentValue.LanguageCode);
        }
    }
}