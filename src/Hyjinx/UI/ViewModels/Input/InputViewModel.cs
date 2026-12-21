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
using Hyjinx.Common.Configuration.Hid.Controller.Motion;
using Hyjinx.Common.Configuration.Hid.Keyboard;
using Hyjinx.Input;
using Hyjinx.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using ConfigGamepadInputId = Hyjinx.Common.Configuration.Hid.Controller.GamepadInputId;
using ConfigStickInputId = Hyjinx.Common.Configuration.Hid.Controller.StickInputId;
using Key = Hyjinx.Common.Configuration.Hid.Key;

namespace Hyjinx.Ava.UI.ViewModels.Input;

public partial class InputViewModel : BaseModel, IDisposable
{
    private readonly ILogger<InputViewModel> _logger =
        Logger.DefaultLoggerFactory.CreateLogger<InputViewModel>();

    private const string ProControllerResource = "Hyjinx/Ava.Assets.Icons.Controller_ProCon.svg";
    private const string JoyConPairResource = "Hyjinx/Ava.Assets.Icons.Controller_JoyConPair.svg";
    private const string JoyConLeftResource = "Hyjinx/Ava.Assets.Icons.Controller_JoyConLeft.svg";
    private const string JoyConRightResource = "Hyjinx/Ava.Assets.Icons.Controller_JoyConRight.svg";
    private readonly MainWindow _mainWindow;

    private bool _isLoaded;

    public IGamepadDriver AvaloniaKeyboardDriver { get; }
    public IGamepad SelectedGamepad { get; private set; }

    [ObservableProperty]
    public partial ObservableCollection<DeviceModel> Devices { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<ControllerModel> Controllers { get; set; }

    [ObservableProperty]
    public partial AvaloniaList<string> ProfilesList { get; set; }

    // XAML Flags
    public bool ShowSettings => Device != null;
    public bool IsController => Device?.Type == DeviceType.Controller;
    public bool IsKeyboard => Device?.Type == DeviceType.Keyboard;

    [ObservableProperty]
    public partial bool IsRight { get; set; }

    [ObservableProperty]
    public partial bool IsLeft { get; set; }

    [ObservableProperty]
    public partial bool IsModified { get; set; }

    public event Action NotifyChangesEvent;

    [ObservableProperty]
    public partial object ConfigViewModel { get; set; }

    private PlayerIndex _playerId;

    public PlayerIndex PlayerId
    {
        get => _playerId;
        set
        {
            if (IsModified)
            {
                return;
            }

            IsModified = false;
            _playerId = value;

            if (!Enum.IsDefined(typeof(PlayerIndex), _playerId))
            {
                _playerId = PlayerIndex.Player1;
            }

            LoadConfiguration();
            LoadDevice();
            LoadProfiles();

            _isLoaded = true;

            OnPropertyChanged();
        }
    }

    private int _controller;

    public int Controller
    {
        get => _controller;
        set
        {
            _controller = value;

            if (_controller == -1)
            {
                _controller = 0;
            }

            if (Controllers.Count > 0 && value < Controllers.Count && _controller > -1)
            {
                ControllerType controller = Controllers[_controller].Type;

                IsLeft = true;
                IsRight = true;

                switch (controller)
                {
                    case ControllerType.Handheld:
                        ControllerImage = JoyConPairResource;
                        break;
                    case ControllerType.ProController:
                        ControllerImage = ProControllerResource;
                        break;
                    case ControllerType.JoyconPair:
                        ControllerImage = JoyConPairResource;
                        break;
                    case ControllerType.JoyconLeft:
                        ControllerImage = JoyConLeftResource;
                        IsRight = false;
                        break;
                    case ControllerType.JoyconRight:
                        ControllerImage = JoyConRightResource;
                        IsLeft = false;
                        break;
                }

                LoadInputDriver();
                LoadProfiles();
            }

            OnPropertyChanged();
            NotifyChanges();
        }
    }
    private string _controllerImage;

    public string ControllerImage
    {
        get => _controllerImage;
        set
        {
            _controllerImage = value;

            OnPropertyChanged();
            OnPropertyChanged(nameof(Image));
        }
    }

    public SvgImage Image
    {
        get
        {
            SvgImage image = new();

            if (!string.IsNullOrWhiteSpace(_controllerImage))
            {
                SvgSource source = SvgSource.LoadFromStream(EmbeddedResources.GetStream(_controllerImage));

                image.Source = source;
            }

            return image;
        }
    }

    [ObservableProperty]
    public partial string ProfileName { get; set; }

    private DeviceModel? _device;

    public DeviceModel? Device
    {
        get => _device;
        set
        {
            OnPropertyChanging();

            _device = value;
            if (_device != null && _device.Type != DeviceType.None)
            {
                LoadControllers();

                if (_isLoaded)
                {
                    LoadConfiguration(LoadDefaultConfiguration());
                }
            }

            OnPropertyChanged();
            NotifyChanges();
        }
    }

    public InputConfig Config { get; set; }

    public InputViewModel(UserControl owner) : this()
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

            _isLoaded = false;

            LoadDevices();

            PlayerId = PlayerIndex.Player1;
        }
    }

    public InputViewModel()
    {
        Controllers = new ObservableCollection<ControllerModel>();
        Devices = new ObservableCollection<DeviceModel>();
        ProfilesList = new AvaloniaList<string>();

        ControllerImage = ProControllerResource;
    }

    private void LoadConfiguration(InputConfig inputConfig = null)
    {
        Config = inputConfig ?? ConfigurationState.Instance.Hid.InputConfig.Value.Find(inputConfig => inputConfig.PlayerIndex == _playerId);

        if (Config is StandardKeyboardInputConfig keyboardInputConfig)
        {
            ConfigViewModel = new KeyboardInputViewModel(this, new KeyboardInputConfig(keyboardInputConfig));
        }

        if (Config is StandardControllerInputConfig controllerInputConfig)
        {
            ConfigViewModel = new ControllerInputViewModel(this, new GamepadInputConfig(controllerInputConfig));
        }
    }

    public void LoadDevice()
    {
        if (Config == null || Config.Backend == InputBackendType.Invalid)
        {
            Device = Devices.FirstOrDefault();
        }
        else
        {
            var type = DeviceType.None;

            if (Config is StandardKeyboardInputConfig)
            {
                type = DeviceType.Keyboard;
            }

            if (Config is StandardControllerInputConfig)
            {
                type = DeviceType.Controller;
            }

            var item = Devices.FirstOrDefault(x => x.Type == type && x.Id == Config.Id);
            if (item != default)
            {
                Device = Devices.SingleOrDefault(o => o.Id == item.Id);
            }
            else
            {
                Device = Devices.FirstOrDefault();
            }
        }
    }

    private void LoadInputDriver()
    {
        if (Device == null || Device.Type == DeviceType.None)
        {
            return;
        }

        string id = GetCurrentGamepadId();        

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
        Dispatcher.UIThread.Post(() =>
        {
            LoadDevices();
        });
    }

    private void HandleOnGamepadConnected(string id)
    {
        Dispatcher.UIThread.Post(() =>
        {
            LoadDevices();
        });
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

    public void LoadControllers()
    {
        Controllers.Clear();

        if (_playerId == PlayerIndex.Handheld)
        {
            Controllers.Add(new(ControllerType.Handheld, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeHandheld]));

            Controller = 0;
        }
        else
        {
            Controllers.Add(new(ControllerType.ProController, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeProController]));
            Controllers.Add(new(ControllerType.JoyconPair, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeJoyConPair]));
            Controllers.Add(new(ControllerType.JoyconLeft, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeJoyConLeft]));
            Controllers.Add(new(ControllerType.JoyconRight, LocaleManager.Instance[LocaleKeys.ControllerSettingsControllerTypeJoyConRight]));

            if (Config != null && Controllers.ToList().FindIndex(x => x.Type == Config.ControllerType) != -1)
            {
                Controller = Controllers.ToList().FindIndex(x => x.Type == Config.ControllerType);
            }
            else
            {
                Controller = 0;
            }
        }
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

    private static string GetShortGamepadId(string str)
    {
        const string Hyphen = "-";
        const int Offset = 1;

        return str[(str.IndexOf(Hyphen) + Offset)..];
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

        lock (Devices)
        {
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

            Device = Devices.FirstOrDefault();
        }
    }

    private string? GetProfileBasePath()
    {
        if (Device == null)
        {
            return null;
        }

        var type = Device.Type;
        string path = AppDataManager.ProfilesDirPath;

        return type switch
        {
            DeviceType.Keyboard => Path.Combine(path, "keyboard"),
            DeviceType.Controller => Path.Combine(path, "controller"),
            _ => path
        };
    }

    private void LoadProfiles()
    {
        ProfilesList.Clear();

        string basePath = GetProfileBasePath();

        if (!Directory.Exists(basePath))
        {
            Directory.CreateDirectory(basePath);
        }

        ProfilesList.Add((LocaleManager.Instance[LocaleKeys.ControllerSettingsProfileDefault]));

        foreach (string profile in Directory.GetFiles(basePath, "*.json", SearchOption.AllDirectories))
        {
            ProfilesList.Add(Path.GetFileNameWithoutExtension(profile));
        }

        if (string.IsNullOrWhiteSpace(ProfileName))
        {
            ProfileName = LocaleManager.Instance[LocaleKeys.ControllerSettingsProfileDefault];
        }
    }

    public InputConfig LoadDefaultConfiguration()
    {
        var activeDevice = Devices.FirstOrDefault();

        if (Device != null)
        {
            activeDevice = Device;
        }

        InputConfig config;
        if (activeDevice.Type == DeviceType.Keyboard)
        {
            string id = activeDevice.Id;

            config = new StandardKeyboardInputConfig
            {
                Version = InputConfig.CurrentVersion,
                Backend = InputBackendType.WindowKeyboard,
                Id = id,
                ControllerType = ControllerType.ProController,
                LeftJoycon = new LeftJoyconCommonConfig<Key>
                {
                    DpadUp = Key.Up,
                    DpadDown = Key.Down,
                    DpadLeft = Key.Left,
                    DpadRight = Key.Right,
                    ButtonMinus = Key.Minus,
                    ButtonL = Key.E,
                    ButtonZl = Key.Q,
                    ButtonSl = Key.Unbound,
                    ButtonSr = Key.Unbound,
                },
                LeftJoyconStick =
                    new JoyconConfigKeyboardStick<Key>
                    {
                        StickUp = Key.W,
                        StickDown = Key.S,
                        StickLeft = Key.A,
                        StickRight = Key.D,
                        StickButton = Key.F,
                    },
                RightJoycon = new RightJoyconCommonConfig<Key>
                {
                    ButtonA = Key.Z,
                    ButtonB = Key.X,
                    ButtonX = Key.C,
                    ButtonY = Key.V,
                    ButtonPlus = Key.Plus,
                    ButtonR = Key.U,
                    ButtonZr = Key.O,
                    ButtonSl = Key.Unbound,
                    ButtonSr = Key.Unbound,
                },
                RightJoyconStick = new JoyconConfigKeyboardStick<Key>
                {
                    StickUp = Key.I,
                    StickDown = Key.K,
                    StickLeft = Key.J,
                    StickRight = Key.L,
                    StickButton = Key.H,
                },
            };
        }
        else if (activeDevice.Type == DeviceType.Controller)
        {
            bool isNintendoStyle = Devices.ToList().Find(x => x.Id == activeDevice.Id).Name.Contains("Nintendo");

            string id = activeDevice.Id.Split(" ")[0];

            config = new StandardControllerInputConfig
            {
                Version = InputConfig.CurrentVersion,
                Backend = InputBackendType.GamepadSDL2,
                Id = id,
                ControllerType = ControllerType.ProController,
                DeadzoneLeft = 0.1f,
                DeadzoneRight = 0.1f,
                RangeLeft = 1.0f,
                RangeRight = 1.0f,
                TriggerThreshold = 0.5f,
                LeftJoycon = new LeftJoyconCommonConfig<ConfigGamepadInputId>
                {
                    DpadUp = ConfigGamepadInputId.DpadUp,
                    DpadDown = ConfigGamepadInputId.DpadDown,
                    DpadLeft = ConfigGamepadInputId.DpadLeft,
                    DpadRight = ConfigGamepadInputId.DpadRight,
                    ButtonMinus = ConfigGamepadInputId.Minus,
                    ButtonL = ConfigGamepadInputId.LeftShoulder,
                    ButtonZl = ConfigGamepadInputId.LeftTrigger,
                    ButtonSl = ConfigGamepadInputId.Unbound,
                    ButtonSr = ConfigGamepadInputId.Unbound,
                },
                LeftJoyconStick = new JoyconConfigControllerStick<ConfigGamepadInputId, ConfigStickInputId>
                {
                    Joystick = ConfigStickInputId.Left,
                    StickButton = ConfigGamepadInputId.LeftStick,
                    InvertStickX = false,
                    InvertStickY = false,
                },
                RightJoycon = new RightJoyconCommonConfig<ConfigGamepadInputId>
                {
                    ButtonA = isNintendoStyle ? ConfigGamepadInputId.A : ConfigGamepadInputId.B,
                    ButtonB = isNintendoStyle ? ConfigGamepadInputId.B : ConfigGamepadInputId.A,
                    ButtonX = isNintendoStyle ? ConfigGamepadInputId.X : ConfigGamepadInputId.Y,
                    ButtonY = isNintendoStyle ? ConfigGamepadInputId.Y : ConfigGamepadInputId.X,
                    ButtonPlus = ConfigGamepadInputId.Plus,
                    ButtonR = ConfigGamepadInputId.RightShoulder,
                    ButtonZr = ConfigGamepadInputId.RightTrigger,
                    ButtonSl = ConfigGamepadInputId.Unbound,
                    ButtonSr = ConfigGamepadInputId.Unbound,
                },
                RightJoyconStick = new JoyconConfigControllerStick<ConfigGamepadInputId, ConfigStickInputId>
                {
                    Joystick = ConfigStickInputId.Right,
                    StickButton = ConfigGamepadInputId.RightStick,
                    InvertStickX = false,
                    InvertStickY = false,
                },
                Motion = new StandardMotionConfigController
                {
                    MotionBackend = MotionInputBackendType.GamepadDriver,
                    EnableMotion = true,
                    Sensitivity = 100,
                    GyroDeadzone = 1,
                },
                Rumble = new RumbleConfigController
                {
                    StrongRumble = 1f,
                    WeakRumble = 1f,
                    EnableRumble = false,
                },
            };
        }
        else
        {
            throw new NotSupportedException($"Device type {activeDevice.Type} is not supported.");
        }

        config.PlayerIndex = _playerId;

        return config;
    }

    public async void LoadProfile()
    {
        if (Device == null)
        {
            return;
        }

        InputConfig config = null;

        if (string.IsNullOrWhiteSpace(ProfileName))
        {
            return;
        }

        if (ProfileName == LocaleManager.Instance[LocaleKeys.ControllerSettingsProfileDefault])
        {
            config = LoadDefaultConfiguration();
        }
        else
        {
            string path = Path.Combine(GetProfileBasePath(), ProfileName + ".json");

            if (!File.Exists(path))
            {
                int index = ProfilesList.IndexOf(ProfileName);
                if (index != -1)
                {
                    ProfilesList.RemoveAt(index);
                }
                return;
            }

            try
            {
                // config = JsonHelper.DeserializeFromFile(path, _serializerContext.InputConfig);
                throw new NotImplementedException();
            }
            catch (JsonException) { }
            catch (InvalidOperationException)
            {
                _logger.LogError(new EventId((int)LogClass.Configuration, nameof(LogClass.Configuration)),
                    "Profile {ProfileName} is incompatible with the current input configuration system.", ProfileName);

                await ContentDialogHelper.CreateErrorDialog(LocaleManager.Instance.UpdateAndGetDynamicValue(LocaleKeys.DialogProfileInvalidProfileErrorMessage, ProfileName));

                return;
            }
        }

        if (config != null)
        {
            _isLoaded = false;

            LoadConfiguration(config);

            LoadDevice();

            _isLoaded = true;

            NotifyChanges();
        }
    }

    public async void SaveProfile()
    {
        if (Device == null)
        {
            return;
        }

        if (ConfigViewModel == null)
        {
            return;
        }

        if (ProfileName == LocaleManager.Instance[LocaleKeys.ControllerSettingsProfileDefault])
        {
            await ContentDialogHelper.CreateErrorDialog(LocaleManager.Instance[LocaleKeys.DialogProfileDefaultProfileOverwriteErrorMessage]);

            return;
        }
        else
        {
            bool validFileName = ProfileName.IndexOfAny(Path.GetInvalidFileNameChars()) == -1;

            if (validFileName)
            {
                string path = Path.Combine(GetProfileBasePath(), ProfileName + ".json");

                InputConfig config = null;

                if (IsKeyboard)
                {
                    config = (ConfigViewModel as KeyboardInputViewModel).Config.GetConfig();
                }
                else if (IsController)
                {
                    config = (ConfigViewModel as ControllerInputViewModel).Config.GetConfig();
                }

                config.ControllerType = Controllers[_controller].Type;

                // string jsonString = JsonHelper.Serialize(config, _serializerContext.InputConfig);
                // await File.WriteAllTextAsync(path, jsonString);

                throw new NotImplementedException();

                LoadProfiles();
            }
            else
            {
                await ContentDialogHelper.CreateErrorDialog(LocaleManager.Instance[LocaleKeys.DialogProfileInvalidProfileNameErrorMessage]);
            }
        }
    }

    public async void RemoveProfile()
    {
        if (Device == null || ProfileName == LocaleManager.Instance[LocaleKeys.ControllerSettingsProfileDefault] || ProfilesList.IndexOf(ProfileName) == -1)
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
            string path = Path.Combine(GetProfileBasePath(), ProfileName + ".json");

            if (File.Exists(path))
            {
                File.Delete(path);
            }

            LoadProfiles();
        }
    }

    public void Save()
    {
        IsModified = false;

        List<InputConfig> newConfig = new();

        newConfig.AddRange(ConfigurationState.Instance.Hid.InputConfig.Value);

        newConfig.Remove(newConfig.Find(x => x == null));

        if (Device == null)
        {
            newConfig.Remove(newConfig.Find(x => x.PlayerIndex == this.PlayerId));
        }
        else
        {
            var device = Device;
            if (device.Type == DeviceType.Keyboard)
            {
                var inputConfig = (ConfigViewModel as KeyboardInputViewModel).Config;
                inputConfig.Id = device.Id;
            }
            else
            {
                var inputConfig = (ConfigViewModel as ControllerInputViewModel).Config;
                inputConfig.Id = device.Id.Split(" ")[0];
            }

            var config = !IsController
                ? (ConfigViewModel as KeyboardInputViewModel).Config.GetConfig()
                : (ConfigViewModel as ControllerInputViewModel).Config.GetConfig();
            config.ControllerType = Controllers[_controller].Type;
            config.PlayerIndex = _playerId;

            int i = newConfig.FindIndex(x => x.PlayerIndex == PlayerId);
            if (i == -1)
            {
                newConfig.Add(config);
            }
            else
            {
                newConfig[i] = config;
            }
        }

        _mainWindow.ViewModel.AppHost?.NpadManager.ReloadConfiguration(newConfig, ConfigurationState.Instance.Hid.EnableKeyboard, ConfigurationState.Instance.Hid.EnableMouse);

        // Atomically replace and signal input change.
        // NOTE: Do not modify InputConfig.Value directly as other code depends on the on-change event.
        ConfigurationState.Instance.Hid.InputConfig.Value = newConfig;
    }

    public void NotifyChange(string property)
    {
        OnPropertyChanged(property);
    }

    public void NotifyChanges()
    {
        OnPropertyChanged(nameof(IsController));
        OnPropertyChanged(nameof(ShowSettings));
        OnPropertyChanged(nameof(IsKeyboard));
        NotifyChangesEvent?.Invoke();
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        _mainWindow.InputManager.GamepadDriver.OnGamepadConnected -= HandleOnGamepadConnected;
        _mainWindow.InputManager.GamepadDriver.OnGamepadDisconnected -= HandleOnGamepadDisconnected;

        _mainWindow.ViewModel.AppHost?.NpadManager.UnblockInputUpdates();

        SelectedGamepad?.Dispose();

        AvaloniaKeyboardDriver.Dispose();
    }
}