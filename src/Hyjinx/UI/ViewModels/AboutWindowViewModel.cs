using Avalonia.Media.Imaging;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using Hyjinx.Ava.Localization;
using System;

namespace Hyjinx.Ava.UI.ViewModels;

public partial class AboutWindowViewModel : BaseModel
{
    [ObservableProperty]
    public partial Bitmap GithubLogo { get; set; }

    [ObservableProperty]
    public partial Bitmap DiscordLogo { get; set; }

    [ObservableProperty]
    public partial Bitmap PatreonLogo { get; set; }

    [ObservableProperty]
    public partial Bitmap TwitterLogo { get; set; }

    [ObservableProperty]
    public partial string Supporters { get; set; }

    public string Version => Program.Version;

    public string Developers => LocaleManager.Instance.UpdateAndGetDynamicValue(LocaleKeys.AboutPageDeveloperListMore,
        "gdkchan, Ac_K, marysaka, rip in peri peri, LDj3SNuD, emmaus, Thealexbarney, GoffyDude, TSRBerry, IsaacMarovitz");

    public AboutWindowViewModel()
    {
        UpdateLogoTheme(App.Current!.RequestedThemeVariant!);
    }

    private void UpdateLogoTheme(ThemeVariant theme)
    {
        Bitmap LoadBitmapForLogo(string logo)
        {
            return new Bitmap(Avalonia.Platform.AssetLoader.Open(new Uri($"resm:Hyjinx.Ava.Assets.Logos.Logo_{logo}_{theme}.png")));
        }

        GithubLogo = LoadBitmapForLogo("GitHub");
        DiscordLogo = LoadBitmapForLogo("Discord");
        PatreonLogo = LoadBitmapForLogo("Patreon");
        TwitterLogo = LoadBitmapForLogo("Twitter");
    }
}