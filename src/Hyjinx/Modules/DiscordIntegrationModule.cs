using DiscordRPC;
using Hyjinx.Ava.Configuration;
using Hyjinx.Ava.Localization;
using Hyjinx.Extensions.Abstractions;
using Hyjinx.Extensions.Abstractions.Events;
using Hyjinx.Logging.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Text;

namespace Hyjinx.Ava.Modules;

internal partial class DiscordIntegrationModule : IModule
{
    /// <summary>
    /// The application id which was registered with Discord.
    /// </summary>
    private const string ApplicationId = "1563339670648004688";

    private const int ApplicationByteLimit = 128;
    private const string Ellipsis = "…";

    private sealed partial class DiscordClientService : ISupportInitialization, IEventHandler<GameStartedEvent>, IEventHandler<GameStoppedEvent>, IEventHandler<ApplicationClosingEvent>, IDisposable
    {
        private readonly IOptionsMonitor<ConfigurationFileFormat> options;
        private readonly IDisposable? onOptionsChangedSubscription;
        private readonly ILogger<DiscordClientService> logger;

        private RichPresence? discordPresenceMain;
        private DiscordRpcClient? discordClient;

        public DiscordClientService(IOptionsMonitor<ConfigurationFileFormat> options, ILogger<DiscordClientService> logger)
        {
            this.options = options;
            this.logger = logger;

            onOptionsChangedSubscription = options.OnChange(OnOptionsChanged);
        }

        ~DiscordClientService()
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

                if (discordClient != null)
                {
                    discordClient.ClearPresence();

                    discordClient.Dispose();
                    discordClient = null;
                }
            }
        }

        public void Handle(ApplicationClosingEvent evnt)
        {
            if (discordClient == null)
            {
                LogDiscordIsCurrentlyDisabled();
                return;
            }

            discordClient.ClearPresence();

            discordClient.Dispose();
            discordClient = null;
        }

        public void Handle(GameStoppedEvent evnt)
        {
            if (discordClient == null)
            {
                LogDiscordIsCurrentlyDisabled();
                return;
            }

            discordClient.SetPresence(discordPresenceMain);
            LogNoGameIsBeingPlayed();
        }

        [LoggerMessage(LogLevel.Information, EventId = (int)LogClass.Application, EventName = nameof(LogClass.Application),
            Message = "Discord is currently disabled, skipping presence update.")]
        private partial void LogDiscordIsCurrentlyDisabled();

        [LoggerMessage(LogLevel.Information, EventId = (int)LogClass.Application, EventName = nameof(LogClass.Application),
            Message = "Discord presence updated to show that no game is being played.")]
        private partial void LogNoGameIsBeingPlayed();

        public void Handle(GameStartedEvent evnt)
        {
            if (discordClient == null)
            {
                LogDiscordIsCurrentlyDisabled();
                return;
            }

            discordClient.SetPresence(new RichPresence
            {
                Assets = new Assets
                {
                    LargeImageKey = "game",
                    LargeImageText = TruncateToByteLength(evnt.ApplicationName, ApplicationByteLimit),
                    SmallImageKey = "logo_small",
                    SmallImageText = LocaleManager.Instance[LocaleKeys.DiscordApplicationDescription],
                },
                Details = TruncateToByteLength($"{LocaleManager.Instance[LocaleKeys.DiscordPlayingLabel]} {evnt.ApplicationName}", ApplicationByteLimit),
                Timestamps = Timestamps.Now,
                Buttons =
                [
                    new Button
                    {
                        Label = "Website",
                        Url = "https://github.org/hyjinx-emu/Hyjinx",
                    },
                ],
            });

            LogGameIsBeingPlayed(evnt.ApplicationName);
        }

        [LoggerMessage(LogLevel.Information, EventId = (int)LogClass.Application, EventName = nameof(LogClass.Application),
            Message = "Discord presence updated to show that '{applicationName}' is being played.")]
        private partial void LogGameIsBeingPlayed(string applicationName);

        private static string TruncateToByteLength(string input, int byteLimit)
        {
            if (Encoding.UTF8.GetByteCount(input) <= byteLimit)
            {
                return input;
            }

            // Find the length to trim the string to guarantee we have space for the trailing ellipsis.
            int trimLimit = byteLimit - Encoding.UTF8.GetByteCount(Ellipsis);

            // Make sure the string is long enough to perform the basic trim.
            // Amount of bytes != Length of the string
            if (input.Length > trimLimit)
            {
                // Basic trim to best case scenario of 1 byte characters.
                input = input[..trimLimit];
            }

            while (Encoding.UTF8.GetByteCount(input) > trimLimit)
            {
                // Remove one character from the end of the string at a time.
                input = input[..^1];
            }

            return input.TrimEnd() + Ellipsis;
        }

        public void Initialize()
        {
            discordPresenceMain = new RichPresence
            {
                Assets = new Assets
                {
                    LargeImageKey = "logo",
                    LargeImageText = LocaleManager.Instance[LocaleKeys.DiscordApplicationDescription],
                },
                Details = LocaleManager.Instance[LocaleKeys.DiscordMainMenuLabel],
                State = LocaleManager.Instance[LocaleKeys.DiscordIdlingLabel],
                Timestamps = Timestamps.Now,
                Buttons =
                [
                    new Button
                    {
                        Label = "Website",
                        Url = "https://github.org/hyjinx-emu/Hyjinx",
                    },
                ],
            };

            if (options.CurrentValue.EnableDiscordIntegration)
            {
                discordClient = CreateClient();
                discordClient.SetPresence(discordPresenceMain);
            }
        }

        private static DiscordRpcClient CreateClient()
        {
            var result = new DiscordRpcClient(ApplicationId);
            result.Initialize();

            return result;
        }

        private void OnOptionsChanged(ConfigurationFileFormat config)
        {
            // If the integration was active, disable it and unload everything.
            if (!config.EnableDiscordIntegration && discordClient != null)
            {
                discordClient.ClearPresence();

                discordClient.Dispose();
                discordClient = null;
            }

            // If we need to activate it and the client isn't active, initialize it.
            if (config.EnableDiscordIntegration && discordClient == null)
            {
                discordClient = CreateClient();
                discordClient.SetPresence(discordPresenceMain);

                LogNoGameIsBeingPlayed();
            }
        }
    }

    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<DiscordClientService>();
        services.AddTransient<ISupportInitialization>(sp => sp.GetRequiredService<DiscordClientService>());

        // Attach the events.
        services.AddTransient<IEventHandler<GameStartedEvent>>(sp => sp.GetRequiredService<DiscordClientService>());
        services.AddTransient<IEventHandler<GameStoppedEvent>>(sp => sp.GetRequiredService<DiscordClientService>());
        services.AddTransient<IEventHandler<ApplicationClosingEvent>>(sp => sp.GetRequiredService<DiscordClientService>());
    }
}