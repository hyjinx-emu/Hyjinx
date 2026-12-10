using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Hyjinx.Ava.Configuration;
using Hyjinx.Ava.Emulation;
using Hyjinx.Ava.Emulation.Library;
using Hyjinx.Ava.UI.Helpers;
using Hyjinx.Ava.UI.ViewModels;
using Hyjinx.Ava.UI.Windows;
using Hyjinx.Common;
using Hyjinx.HLE.Utilities;
using LibHac.Ncm;
using LibHac.Tools.FsSystem.NcaUtils;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static Hyjinx.Ava.Configuration.ConfigurationState.UISection;

namespace Hyjinx.Ava.UI.Views.Main;

internal partial class MainMenuBarView : UserControl
{
    public MainWindow Window { get; private set; }
    public MainWindowViewModel ViewModel { get; private set; }

    public MainMenuBarView()
    {
        InitializeComponent();

        ToggleFileTypesMenuItem.ItemsSource = GenerateToggleFileTypeItems();
        ChangeLanguageMenuItem.ItemsSource = GenerateLanguageMenuItems();
    }

    private CheckBox[] GenerateToggleFileTypeItems()
    {
        static bool GetConfigValue(FileTypes type, ShownFileTypeSettings config) => type switch
        {
            FileTypes.NSP => config.NSP.Value,
            FileTypes.PFS0 => config.PFS0.Value,
            FileTypes.XCI => config.XCI.Value,
            FileTypes.NCA => config.NCA.Value,
            FileTypes.NRO => config.NRO.Value,
            FileTypes.NSO => config.NSO.Value,
            _ => throw new NotSupportedException($"The value '{type}' is not supported.")
        };

        List<CheckBox> checkBoxes = new();

        foreach (var item in Enum.GetValues(typeof(FileTypes)))
        {
            string fileName = Enum.GetName(typeof(FileTypes), item);
            checkBoxes.Add(new CheckBox
            {
                Content = $".{fileName}",
                IsChecked = GetConfigValue((FileTypes)item, ConfigurationState.Instance.UI.ShownFileTypes),
                Command = MiniCommand.Create(() => Window.ToggleFileType(fileName)),
            });
        }

        return checkBoxes.ToArray();
    }

    private MenuItem[] GenerateLanguageMenuItems()
    {
        List<MenuItem> menuItems = new();

        string localePath = "Hyjinx/Ava/Assets/Locales";
        string localeExt = ".json";

        string[] localesPath = EmbeddedResources.GetAllAvailableResources(localePath, localeExt);

        Array.Sort(localesPath);

        foreach (string locale in localesPath)
        {
            string languageCode = Path.GetFileNameWithoutExtension(locale).Split('.').Last();
            string languageJson = EmbeddedResources.ReadAllText($"{localePath}/{languageCode}{localeExt}");
            var strings = JsonHelper.Deserialize(languageJson, CommonJsonContext.Default.StringDictionary);

            if (!strings.TryGetValue("Language", out string? languageName))
            {
                languageName = languageCode;
            }

            MenuItem menuItem = new()
            {
                Header = languageName,
                Command = MiniCommand.Create(() =>
                {
                    Window.ViewModel.ChangeLanguage(languageCode);
                }),
            };

            menuItems.Add(menuItem);
        }

        return menuItems.ToArray();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        if (VisualRoot is MainWindow window)
        {
            Window = window;
        }

        ViewModel = Window.ViewModel;
        DataContext = ViewModel;
    }

    private async void StopEmulation_Click(object sender, RoutedEventArgs e)
    {
        await Window.ViewModel.AppHost?.ShowExitPrompt();
    }

    private void PauseEmulation_Click(object sender, RoutedEventArgs e)
    {
        Window.ViewModel.AppHost?.Pause();
    }

    private void ResumeEmulation_Click(object sender, RoutedEventArgs e)
    {
        Window.ViewModel.AppHost?.Resume();
    }

    public async void OpenSettings(object sender, RoutedEventArgs e)
    {
        Window.SettingsWindow = new(Window.VirtualFileSystem, Window.ContentManager);

        await Window.SettingsWindow.ShowDialog(Window);

        Window.SettingsWindow = null;

        ViewModel.LoadConfigurableHotKeys();
    }

    public async void OpenMiiApplet(object sender, RoutedEventArgs e)
    {
        string contentPath = ViewModel.ContentManager.GetInstalledContentPath(0x0100000000001009, StorageId.BuiltInSystem, NcaContentType.Program);

        if (!string.IsNullOrEmpty(contentPath))
        {
            ApplicationData applicationData = new()
            {
                Name = "miiEdit",
                Id = 0x0100000000001009,
                Path = contentPath,
            };

            await ViewModel.LoadApplicationAsync(applicationData, ViewModel.IsFullScreen || ViewModel.StartGamesInFullscreen);
        }
    }

    public async void OpenAmiiboWindow(object sender, RoutedEventArgs e)
    {
        if (!ViewModel.IsAmiiboRequested)
        {
            return;
        }

        if (ViewModel.AppHost.Device.System.SearchingForAmiibo(out int deviceId))
        {
            string titleId = ViewModel.AppHost.Device.Processes.ActiveApplication.ProgramIdText.ToUpper();
            AmiiboWindow window = new(ViewModel.ShowAll, ViewModel.LastScannedAmiiboId, titleId);

            await window.ShowDialog(Window);

            if (window.IsScanned)
            {
                ViewModel.ShowAll = window.ViewModel.ShowAllAmiibo;
                ViewModel.LastScannedAmiiboId = window.ScannedAmiibo.GetId();

                ViewModel.AppHost.Device.System.ScanAmiibo(deviceId, ViewModel.LastScannedAmiiboId, window.ViewModel.UseRandomUuid);
            }
        }
    }

    // TODO: Viper - Fix modding support (BEGIN)
    //public async void OpenCheatManagerForCurrentApp(object sender, RoutedEventArgs e)
    //{
    //    if (!ViewModel.IsGameRunning)
    //    {
    //        return;
    //    }

    //    string name = ViewModel.AppHost.Device.Processes.ActiveApplication.ApplicationControlProperties.Title[(int)ViewModel.AppHost.Device.System.State.DesiredTitleLanguage].NameString.ToString();

    //    await new CheatWindow(
    //        Window.VirtualFileSystem,
    //        ViewModel.AppHost.Device.Processes.ActiveApplication.ProgramIdText,
    //        name,
    //        Window.ViewModel.SelectedApplication.Path).ShowDialog(Window);

    //    ViewModel.AppHost.Device.EnableCheats();
    //}
    // TODO: Viper - Fix modding support (END)

    private void ScanAmiiboMenuItem_AttachedToVisualTree(object sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is MenuItem)
        {
            ViewModel.IsAmiiboRequested = Window.ViewModel.AppHost.Device.System.SearchingForAmiibo(out _);
        }
    }

    private async void ChangeWindowSize_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem item)
        {
            int height;
            int width;

            switch (item.Tag)
            {
                case "720":
                    height = 720;
                    width = 1280;
                    break;

                case "1080":
                    height = 1080;
                    width = 1920;
                    break;

                default:
                    throw new ArgumentNullException($"Invalid Tag for {item}");
            }

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                ViewModel.WindowState = WindowState.Normal;

                height += (int)Window.StatusBarHeight + (int)Window.MenuBarHeight;

                Window.Arrange(new Rect(Window.Position.X, Window.Position.Y, width, height));
            });
        }
    }

    public async void OpenAboutWindow(object sender, RoutedEventArgs e)
    {
        await AboutWindow.Show();
    }

    public void CloseWindow(object sender, RoutedEventArgs e)
    {
        Window.Close();
    }
}