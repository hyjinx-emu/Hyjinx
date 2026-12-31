using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Hyjinx.Ava.Configuration;
using Hyjinx.Ava.Emulation;
using Hyjinx.Ava.UI.Windows;
using Hyjinx.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Diagnostics;

namespace Hyjinx.Ava;

internal partial class App : Application
{
    private readonly IOptionsMonitor<ConfigurationFileFormat> options;
    private readonly IDisposable? onOptionsChangedSubscription;
    private readonly ILogger<App> logger;
    private readonly IServiceProvider applicationServices;

    public App(IOptionsMonitor<ConfigurationFileFormat> options, ILogger<App> logger, IServiceProvider applicationServices)
    {
        this.options = options;
        this.logger = logger;
        this.applicationServices = applicationServices;

        onOptionsChangedSubscription = options.OnChange(OnOptionsChanged);
    }

    public override void Initialize()
    {
        Name = "Hyjinx";

        AvaloniaXamlLoader.Load(this);

        if (OperatingSystem.IsMacOS())
        {
            Process.Start("/usr/bin/defaults", "write org.hyjinx.Hyjinx ApplePressAndHoldEnabled -bool false");
        }
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = applicationServices.GetRequiredService<MainWindow>();
        }

        base.OnFrameworkInitializationCompleted();

        if (!Design.IsDesignMode)
        {
            ApplyConfiguredTheme();
        }
    }

    private void OnOptionsChanged(ConfigurationFileFormat config)
    {
        Dispatcher.UIThread.Invoke(() => ApplyConfiguredTheme(config));
    }

    public void ApplyConfiguredTheme()
    {
        ApplyConfiguredTheme(options.CurrentValue);
    }

    private void ApplyConfiguredTheme(ConfigurationFileFormat config)
    {
        try
        {
            string baseStyle = config.BaseStyle;
            if (string.IsNullOrWhiteSpace(baseStyle))
            {
                baseStyle = "Auto";
            }

            ThemeManager.OnThemeChanged();

            RequestedThemeVariant = baseStyle switch
            {
                "Auto" => DetectSystemTheme(),
                "Light" => ThemeVariant.Light,
                "Dark" => ThemeVariant.Dark,
                _ => ThemeVariant.Default,
            };
        }
        catch (Exception ex)
        {
            LogFailedToApplyTheme(ex);
        }
    }

    [LoggerMessage(LogLevel.Warning,
        EventId = (int)LogClass.Application, EventName = nameof(LogClass.Application),
        Message = "Failed to apply theme, a restart is needed to apply the selected theme.")]
    private partial void LogFailedToApplyTheme(Exception exception);

    /// <summary>
    /// Converts a PlatformThemeVariant value to the corresponding ThemeVariant value.
    /// </summary>
    public static ThemeVariant ConvertThemeVariant(PlatformThemeVariant platformThemeVariant) =>
        platformThemeVariant switch
        {
            PlatformThemeVariant.Dark => ThemeVariant.Dark,
            PlatformThemeVariant.Light => ThemeVariant.Light,
            _ => ThemeVariant.Default,
        };

    public static ThemeVariant DetectSystemTheme()
    {
        if (Current is App app)
        {
            var colorValues = app.PlatformSettings!.GetColorValues();

            return ConvertThemeVariant(colorValues.ThemeVariant);
        }

        return ThemeVariant.Default;
    }
}