using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Svg.Skia;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Hyjinx.Ava.Configuration;
using Hyjinx.Ava.Emulation.Input;
using Hyjinx.Ava.Localization;
using Hyjinx.Ava.UI.Helpers;
using Hyjinx.Ava.UI.Models;
using Hyjinx.Ava.UI.Models.Input;
using Hyjinx.Ava.UI.Windows;
using Hyjinx.Common;
using Hyjinx.Common.Configuration;
using Hyjinx.Common.Configuration.Hid;
using Hyjinx.Common.Configuration.Hid.Controller;
using Hyjinx.Common.Configuration.Hid.Keyboard;
using Hyjinx.Input;
using Hyjinx.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;

namespace Hyjinx.Ava.UI.ViewModels.Input;

public partial class InputViewModel : BaseModel, IDisposable
{
    /// <summary>
    /// Defines the list of players to load into the user interface.
    /// </summary>
    private static readonly List<PlayerModel> AvailablePlayers =
    [
        new PlayerModel(PlayerIndex.Player1, LocaleManager.Instance[LocaleKeys.ControllerSettingsPlayer1]),
        new PlayerModel(PlayerIndex.Player2, LocaleManager.Instance[LocaleKeys.ControllerSettingsPlayer2]),
        new PlayerModel(PlayerIndex.Player3, LocaleManager.Instance[LocaleKeys.ControllerSettingsPlayer3]),
        new PlayerModel(PlayerIndex.Player4, LocaleManager.Instance[LocaleKeys.ControllerSettingsPlayer4]),
        new PlayerModel(PlayerIndex.Player5, LocaleManager.Instance[LocaleKeys.ControllerSettingsPlayer5]),
        new PlayerModel(PlayerIndex.Player6, LocaleManager.Instance[LocaleKeys.ControllerSettingsPlayer6]),
        new PlayerModel(PlayerIndex.Player7, LocaleManager.Instance[LocaleKeys.ControllerSettingsPlayer7]),
        new PlayerModel(PlayerIndex.Player8, LocaleManager.Instance[LocaleKeys.ControllerSettingsPlayer8]),
        new PlayerModel(PlayerIndex.Handheld, LocaleManager.Instance[LocaleKeys.ControllerSettingsHandheld])
    ];

    private readonly ILogger<InputViewModel> _logger =
        Logger.DefaultLoggerFactory.CreateLogger<InputViewModel>();

    private const string ProControllerResource = "Hyjinx/Ava.Assets.Icons.Controller_ProCon.svg";
    private const string JoyConPairResource = "Hyjinx/Ava.Assets.Icons.Controller_JoyConPair.svg";
    private const string JoyConLeftResource = "Hyjinx/Ava.Assets.Icons.Controller_JoyConLeft.svg";
    private const string JoyConRightResource = "Hyjinx/Ava.Assets.Icons.Controller_JoyConRight.svg";
    private readonly MainWindow _mainWindow;

    /// <summary>
    /// Occurs when changes have occurred.
    /// </summary>
    public event Action NotifyChangesEvent;

    /// <summary>
    /// Gets the keyboard driver.
    /// </summary>
    public IGamepadDriver AvaloniaKeyboardDriver { get; }

    /// <summary>
    /// Gets the gamepad driver.
    /// </summary>
    public IGamepad SelectedGamepad { get; private set; }

    [ObservableProperty]
    public partial bool IsModified { get; set; }

    public AvaloniaList<PlayerInputViewModel> Players { get; } = new();

    private PlayerInputViewModel? _selectedPlayer;

    public PlayerInputViewModel? SelectedPlayer
    {
        get => _selectedPlayer;
        set
        {
            OnPropertyChanging();
            _selectedPlayer = value;
            OnPropertyChanged();

            LoadPlayer();
        }
    }

    [ObservableProperty]
    public partial ReadOnlyCollection<ControllerModel> Controllers { get; set; }

    /// <summary>
    /// Gets the controller.
    /// </summary>
    public ControllerModel? Controller
    {
        get => SelectedPlayer?.Controller;
        set
        {
            if (SelectedPlayer == null)
            {
                return;
            }

            OnPropertyChanging();
            SelectedPlayer.Controller = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsLeft));
            OnPropertyChanged(nameof(IsRight));

            RefreshControllerImage();
            NotifyChanges();
        }
    }

    private void RefreshControllerImage()
    {
        ControllerImage = Controller?.Type switch
        {
            ControllerType.Handheld => JoyConPairResource,
            ControllerType.ProController => ProControllerResource,
            ControllerType.JoyconPair => JoyConPairResource,
            ControllerType.JoyconLeft => JoyConLeftResource,
            ControllerType.JoyconRight => JoyConRightResource,
            _ => null
        };
    }

    public bool IsRight => Controller?.Type != ControllerType.JoyconLeft;

    public bool IsLeft => Controller?.Type != ControllerType.JoyconRight;

    private string? _controllerImage;

    public string? ControllerImage
    {
        get => _controllerImage;
        set
        {
            _controllerImage = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(Image));
        }
    }

    public SvgImage? Image
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(ControllerImage))
            {
                return new SvgImage
                {
                    Source = SvgSource.LoadFromStream(EmbeddedResources.GetStream(ControllerImage))
                };
            }

            return null;
        }
    }

    [ObservableProperty]
    public partial AvaloniaList<string> ProfilesList { get; set; } = new();

    private string? _profileName;

    /// <summary>
    /// The current selected profile name.
    /// </summary>
    /// <remarks>This value must be present in the <see cref="ProfilesList"/> to be used.</remarks>
    public string? ProfileName
    {
        get => _profileName;
        set
        {
            OnPropertyChanging();
            _profileName = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanRemoveProfile));

            LoadProfile();
        }
    }

    /// <summary>
    /// The custom profile name the user has entered.
    /// </summary>
    /// <remarks>This will contain a new profile name.</remarks>
    [ObservableProperty]
    public partial string? CustomProfileName { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<DeviceModel> Devices { get; set; } = new();

    public DeviceModel? Device
    {
        get => SelectedPlayer?.Device;
        set
        {
            if (SelectedPlayer == null)
            {
                return;
            }

            OnPropertyChanging();
            SelectedPlayer.Device = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ShowSettings));
            OnPropertyChanged(nameof(IsController));
            OnPropertyChanged(nameof(IsKeyboard));

            NotifyChanges();
        }
    }

    public bool ShowSettings => Device != null;
    public bool IsController => Device?.Type == DeviceType.Controller;
    public bool IsKeyboard => Device?.Type == DeviceType.Keyboard;

    public InputViewModel(UserControl owner)
    {
        if (!IsDesignMode)
        {
            _mainWindow =
                (MainWindow)((IClassicDesktopStyleApplicationLifetime)Application.Current
                    .ApplicationLifetime).MainWindow;

            AvaloniaKeyboardDriver = new AvaloniaKeyboardDriver(owner);

            _mainWindow.InputManager.GamepadDriver.OnGamepadConnected += HandleOnGamepadConnected;
            _mainWindow.InputManager.GamepadDriver.OnGamepadDisconnected += HandleOnGamepadDisconnected;

            _mainWindow.ViewModel.AppHost?.NpadManager.BlockInputUpdates();

            LoadDevices();
            LoadProfiles();
        }
    }

    ~InputViewModel()
    {
        Dispose(false);
    }

    private void LoadInputDriver()
    {
        if (Device == null || Device.Type == DeviceType.None)
        {
            return;
        }

        string? id = GetCurrentGamepadId();
        if (id == null)
        {
            return;
        }

        if (Device.Type == DeviceType.Keyboard)
        {
            if (_mainWindow.InputManager.KeyboardDriver is AvaloniaKeyboardDriver)
            {
                // NOTE: To get input in this window, we need to bind a custom keyboard driver instead of using the InputManager one as the main window isn't focused...
                SelectedGamepad = AvaloniaKeyboardDriver.GetGamepad(id);
            }
            else
            {
                SelectedGamepad = _mainWindow.InputManager.KeyboardDriver.GetGamepad(id);
            }
        }
        else if (Device.Type == DeviceType.Controller)
        {
            SelectedGamepad = _mainWindow.InputManager.GamepadDriver.GetGamepad(id);
        }
    }

    private void HandleOnGamepadDisconnected(string id)
    {
        Dispatcher.UIThread.Post(LoadDevices);
    }

    private void HandleOnGamepadConnected(string id)
    {
        Dispatcher.UIThread.Post(LoadDevices);
    }

    private string? GetCurrentGamepadId()
    {
        if (Device == null)
        {
            return string.Empty;
        }

        if (Device.Type == DeviceType.None)
        {
            return null;
        }

        return Device.Id.Split(" ")[0];
    }

    private static ReadOnlyCollection<ControllerModel> HandheldControllers { get; } =
        [
            new(ControllerType.Handheld, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeHandheld])
        ];

    private static ReadOnlyCollection<ControllerModel> StandardControllers { get; } =
        [
            new(ControllerType.ProController, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeProController]),
            new(ControllerType.JoyconPair, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeJoyConPair]),
            new(ControllerType.JoyconLeft, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeJoyConLeft]),
            new(ControllerType.JoyconRight, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeJoyConRight])
        ];

    private static ReadOnlyCollection<ControllerModel> GetControllersForPlayer(PlayerIndex playerId)
    {
        if (playerId == PlayerIndex.Handheld)
        {
            return HandheldControllers;
        }

        return StandardControllers;
    }

    private static string GetShortGamepadName(string str)
    {
        const string Ellipsis = "...";
        const int MaxSize = 50;

        if (str.Length > MaxSize)
        {
            return $"{str.AsSpan(0, MaxSize - Ellipsis.Length)}{Ellipsis}";
        }

        return str;
    }

    public void LoadDevices()
    {
        string GetGamepadName(IGamepad gamepad, int controllerNumber)
        {
            return $"{GetShortGamepadName(gamepad.Name)} ({controllerNumber})";
        }

        string GetUniqueGamepadName(IGamepad gamepad, ref int controllerNumber)
        {
            string name = GetGamepadName(gamepad, controllerNumber);

            if (Devices.Any(controller => controller.Name == name))
            {
                controllerNumber++;
                name = GetGamepadName(gamepad, controllerNumber);
            }

            return name;
        }

        Devices.Clear();
        Devices.Add(new(DeviceType.None, "disabled", LocaleManager.Instance[LocaleKeys.ControllerSettingsDeviceDisabled]));

        foreach (string id in _mainWindow.InputManager.KeyboardDriver.GamepadsIds)
        {
            using IGamepad gamepad = _mainWindow.InputManager.KeyboardDriver.GetGamepad(id);

            if (gamepad != null)
            {
                Devices.Add(new(DeviceType.Keyboard, id, $"{GetShortGamepadName(gamepad.Name)}"));
            }
        }

        int controllerNumber = 0;
        foreach (string id in _mainWindow.InputManager.GamepadDriver.GamepadsIds)
        {
            using IGamepad gamepad = _mainWindow.InputManager.GamepadDriver.GetGamepad(id);

            if (gamepad != null)
            {
                string name = GetUniqueGamepadName(gamepad, ref controllerNumber);
                Devices.Add(new(DeviceType.Controller, id, name));
            }
        }
    }

    private bool _isLoaded;

    public bool IsLoaded
    {
        get => _isLoaded;
        private set
        {
            OnPropertyChanging();
            _isLoaded = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanSaveProfile));
        }
    }

    private void LoadProfiles()
    {
        ProfilesList.Clear();
        ProfilesList.Add(LocaleManager.Instance[LocaleKeys.ControllerSettingsProfileDefault]);

        string basePath = AppDataManager.ProfilesDirPath;
        if (Directory.Exists(basePath))
        {
            foreach (string profile in Directory.GetFiles(basePath, "*.json", SearchOption.AllDirectories))
            {
                var profileName = Path.GetFileNameWithoutExtension(profile);
                if (ProfilesList.Contains(profileName))
                {
                    continue;
                }

                ProfilesList.Add(profileName);
            }
        }
    }

    /// <summary>
    /// Loads the default profile.
    /// </summary>
    public void LoadDefaultProfile()
    {
        ProfileName = ProfilesList.FirstOrDefault();
    }

    /// <summary>
    /// Loads the currently configured profile.
    /// </summary>
    public async void LoadProfile()
    {
        if (string.IsNullOrEmpty(ProfileName))
        {
            return;
        }

        var profileConfigFile = AppDataManager.GetProfileConfigPath(ProfileName);
        if (!File.Exists(profileConfigFile))
        {
            // The expected profile doesn't exist on disk, remove it from the list.
            var index = ProfilesList.IndexOf(ProfileName);
            if (index != -1)
            {
                ProfilesList.RemoveAt(index);
            }

            return;
        }

        ProfileFileFormat profile;

        try
        {
            profile = ProfileFileFormat.Read(profileConfigFile);
        }
        catch (InvalidOperationException)
        {
            _logger.LogError(new EventId((int)LogClass.Configuration, nameof(LogClass.Configuration)),
                "Profile {ProfileName} is incompatible with the current input configuration system.", ProfileName);

            await ContentDialogHelper.CreateErrorDialog(LocaleManager.Instance.UpdateAndGetDynamicValue(LocaleKeys.DialogProfileInvalidProfileErrorMessage, ProfileName));
            return;
        }

        LoadProfile(profile);
        SelectedPlayer = Players.FirstOrDefault();
    }

    private void LoadProfile(ProfileFileFormat profile)
    {
        IsLoaded = false;

        SelectedPlayer = null;
        Players.Clear();

        foreach (var player in AvailablePlayers)
        {
            string deviceId = "disabled";
            DeviceType deviceType = DeviceType.None;
            ControllerType controllerType = ControllerType.ProController;

            if (player.Id == PlayerIndex.Handheld)
            {
                // The handheld player requires the handheld controller.
                controllerType = ControllerType.Handheld;
            }

            var keyboardConfig = profile.InputOptions.KeyboardBindings.SingleOrDefault(o => o.PlayerIndex == player.Id);
            if (keyboardConfig == null)
            {
                keyboardConfig = StandardKeyboardInputConfig.CreateDefault();
                keyboardConfig.PlayerIndex = player.Id;
            }
            else
            {
                deviceId = keyboardConfig.Id;
                deviceType = DeviceType.Keyboard;
                controllerType = keyboardConfig.ControllerType;
            }

            var controllerConfig = profile.InputOptions.ControllerBindings.SingleOrDefault(o => o.PlayerIndex == player.Id);
            if (controllerConfig == null)
            {
                controllerConfig = StandardControllerInputConfig.CreateDefault();
                controllerConfig.PlayerIndex = player.Id;
            }
            else
            {
                deviceId = controllerConfig.Id;
                deviceType = DeviceType.Controller;
                controllerType = controllerConfig.ControllerType;
            }

            var controllers = GetControllersForPlayer(player.Id);

            Players.Add(new PlayerInputViewModel
            {
                Player = player,
                Device = Devices.SingleOrDefault(o => o.Type == deviceType && o.Id == deviceId),
                Controller = controllers.SingleOrDefault(o => o.Type == controllerType),
                KeyboardConfig = new KeyboardInputViewModel(this, new KeyboardInputConfig(keyboardConfig)),
                ControllerConfig = new ControllerInputViewModel(this, new GamepadInputConfig(controllerConfig))
            });
        }

        IsLoaded = true;
    }

    private void LoadPlayer()
    {
        if (SelectedPlayer == null)
        {
            Controllers = GetControllersForPlayer(PlayerIndex.Player1);
        }
        else
        {
            Controllers = GetControllersForPlayer(SelectedPlayer.Player.Id);
        }

        OnPropertyChanged(nameof(Device));
        OnPropertyChanged(nameof(ShowSettings));
        OnPropertyChanged(nameof(IsController));
        OnPropertyChanged(nameof(IsKeyboard));
        OnPropertyChanged(nameof(Controller));
        OnPropertyChanged(nameof(IsLeft));
        OnPropertyChanged(nameof(IsRight));

        RefreshControllerImage();
        LoadInputDriver();

        NotifyChanges();
    }

    public bool CanSaveProfile => IsLoaded;

    public async void SaveProfile()
    {
        bool isNewProfile = false;

        var profileName = ProfileName;
        if (string.IsNullOrEmpty(profileName) && !string.IsNullOrWhiteSpace(CustomProfileName))
        {
            profileName = CustomProfileName;
            isNewProfile = true;
        }

        bool validFileName = !string.IsNullOrWhiteSpace(profileName) && profileName.IndexOfAny(Path.GetInvalidFileNameChars()) == -1;
        if (!validFileName)
        {
            await ContentDialogHelper.CreateErrorDialog(LocaleManager.Instance[LocaleKeys.DialogProfileInvalidProfileNameErrorMessage]);
            return;
        }

        var profileFileName = AppDataManager.GetProfileConfigPath(profileName!);
        ProfileFileFormat profile = new();

        profile.InputOptions.ControllerBindings = Players.Where(o => o.IsController).Select(o =>
        {
            var result = o.ControllerConfig.Config.GetConfig();

            result.PlayerIndex = o.Player.Id;
            result.Id = o.Device!.Id;
            result.ControllerType = o.Controller!.Type;

            return result;
        }).ToList();

        profile.InputOptions.KeyboardBindings = Players.Where(o => o.IsKeyboard).Select(o =>
        {
            var result = o.KeyboardConfig.Config.GetConfig();

            result.PlayerIndex = o.Player.Id;
            result.Id = o.Device!.Id;
            result.ControllerType = o.Controller!.Type;

            return result;
        }).ToList();

        profile.Save(profileFileName);

        if (isNewProfile)
        {
            // The profile is new, reload the list of profiles and activate it.
            LoadProfiles();
            ProfileName = profileName;
            CustomProfileName = null;
        }
    }

    public bool CanRemoveProfile => !string.IsNullOrEmpty(ProfileName)
        && !string.Equals(ProfileName, LocaleManager.Instance[LocaleKeys.ControllerSettingsProfileDefault], StringComparison.CurrentCulture)
        && File.Exists(AppDataManager.GetProfileConfigPath(ProfileName));

    public async void RemoveProfile()
    {
        if (string.IsNullOrEmpty(ProfileName))
        {
            return;
        }

        UserResult result = await ContentDialogHelper.CreateConfirmationDialog(
            LocaleManager.Instance[LocaleKeys.DialogProfileDeleteProfileTitle],
            LocaleManager.Instance[LocaleKeys.DialogProfileDeleteProfileMessage],
            LocaleManager.Instance[LocaleKeys.InputDialogYes],
            LocaleManager.Instance[LocaleKeys.InputDialogNo],
            LocaleManager.Instance[LocaleKeys.HyjinxConfirm]);

        if (result == UserResult.Yes)
        {
            string path = AppDataManager.GetProfileConfigPath(ProfileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            LoadProfiles();
            ProfileName = ProfilesList.FirstOrDefault();
        }
    }

    public void NotifyChanges()
    {
        NotifyChangesEvent?.Invoke();
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        _mainWindow.InputManager.GamepadDriver.OnGamepadConnected -= HandleOnGamepadConnected;
        _mainWindow.InputManager.GamepadDriver.OnGamepadDisconnected -= HandleOnGamepadDisconnected;

        _mainWindow.ViewModel.AppHost?.NpadManager.UnblockInputUpdates();

        SelectedGamepad?.Dispose();
        AvaloniaKeyboardDriver.Dispose();
    }
}