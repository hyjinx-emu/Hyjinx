using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using Hyjinx.Audio.Backends.OpenAL;
using Hyjinx.Audio.Backends.SDL2;
using Hyjinx.Audio.Backends.SoundIo;
using Hyjinx.Ava.Configuration;
using Hyjinx.Ava.Configuration.System;
using Hyjinx.Ava.Localization;
using Hyjinx.Ava.UI.Helpers;
using Hyjinx.Ava.UI.Models.Input;
using Hyjinx.Ava.UI.Windows;
using Hyjinx.Common.Configuration;
using Hyjinx.Graphics.GAL;
using Hyjinx.Graphics.Vulkan;
using Hyjinx.HLE.FileSystem;
using Hyjinx.HLE.HOS;
using Hyjinx.HLE.HOS.Services.Ldn.UserServiceCreator;
using Hyjinx.HLE.HOS.Services.Time.TimeZone;
using LibHac.Tools.FsSystem;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AntiAliasing = Hyjinx.Ava.Configuration.AntiAliasing;
using ScalingFilter = Hyjinx.Ava.Configuration.ScalingFilter;
using TimeZone = Hyjinx.Ava.UI.Models.TimeZone;

namespace Hyjinx.Ava.UI.ViewModels;

public partial class SettingsViewModel : BaseModel
{
    private readonly VirtualFileSystem _virtualFileSystem;
    private readonly ContentManager _contentManager;
    private TimeZoneContentManager _timeZoneContentManager;

    private readonly List<string> _validTzRegions;

    private readonly Dictionary<string, string> _networkInterfaces;

    private float _customResolutionScale;
    private int _resolutionScale;
    private int _graphicsBackendMultithreadingIndex;
    private float _volume;
    private readonly List<string> _gpuIds = new();
    private int _graphicsBackendIndex;
    private int _scalingFilter;
    private int _scalingFilterLevel;

    public event Action CloseWindow;
    public event Action SaveSettingsEvent;
    private int _networkInterfaceIndex;
    private int _multiplayerModeIndex;

    public int ResolutionScale
    {
        get => _resolutionScale;
        set
        {
            _resolutionScale = value;

            OnPropertyChanged(nameof(CustomResolutionScale));
            OnPropertyChanged(nameof(IsCustomResolutionScaleActive));
        }
    }

    public int GraphicsBackendMultithreadingIndex
    {
        get => _graphicsBackendMultithreadingIndex;
        set
        {
            _graphicsBackendMultithreadingIndex = value;

            if (_graphicsBackendMultithreadingIndex != (int)ConfigurationState.Instance.Graphics.BackendThreading.Value)
            {
                Dispatcher.UIThread.InvokeAsync(() =>
                     ContentDialogHelper.CreateInfoDialog(LocaleManager.Instance[LocaleKeys.DialogSettingsBackendThreadingWarningMessage],
                        "",
                        "",
                        LocaleManager.Instance[LocaleKeys.InputDialogOk],
                        LocaleManager.Instance[LocaleKeys.DialogSettingsBackendThreadingWarningTitle])
                );
            }

            OnPropertyChanged();
        }
    }

    public float CustomResolutionScale
    {
        get => _customResolutionScale;
        set
        {
            _customResolutionScale = MathF.Round(value, 1);

            OnPropertyChanged();
        }
    }

    [ObservableProperty]
    public partial bool IsVulkanAvailable { get; set; } = true;

    public bool IsOpenGLAvailable => !OperatingSystem.IsMacOS();

    public bool IsHypervisorAvailable => OperatingSystem.IsMacOS() && RuntimeInformation.ProcessArchitecture == Architecture.Arm64;

    [ObservableProperty]
    public partial bool DirectoryChanged { get; set; }

    public bool IsMacOS => OperatingSystem.IsMacOS();

    [ObservableProperty]
    public partial bool EnableDiscordIntegration { get; set; }

    [ObservableProperty]
    public partial bool CheckUpdatesOnStart { get; set; }

    [ObservableProperty]
    public partial bool ShowConfirmExit { get; set; }

    [ObservableProperty]
    public partial bool RememberWindowState { get; set; }

    [ObservableProperty]
    public partial int HideCursor { get; set; }

    [ObservableProperty]
    public partial bool EnableDockedMode { get; set; }

    [ObservableProperty]
    public partial bool EnableKeyboard { get; set; }

    [ObservableProperty]
    public partial bool EnableMouse { get; set; }

    [ObservableProperty]
    public partial bool EnableVsync { get; set; }

    [ObservableProperty]
    public partial bool EnablePptc { get; set; }

    [ObservableProperty]
    public partial bool EnableInternetAccess { get; set; }

    [ObservableProperty]
    public partial bool EnableFsIntegrityChecks { get; set; }

    [ObservableProperty]
    public partial bool IgnoreMissingServices { get; set; }

    [ObservableProperty]
    public partial bool ExpandDramSize { get; set; }

    [ObservableProperty]
    public partial bool EnableShaderCache { get; set; }

    [ObservableProperty]
    public partial bool EnableTextureRecompression { get; set; }

    [ObservableProperty]
    public partial bool EnableMacroHLE { get; set; }

    [ObservableProperty]
    public partial bool EnableColorSpacePassthrough { get; set; }

    public bool ColorSpacePassthroughAvailable => IsMacOS;

    [ObservableProperty]
    public partial bool EnableFileLog { get; set; }

    [ObservableProperty]
    public partial bool EnableUILog { get; set; }

    [ObservableProperty]
    public partial bool EnableStub { get; set; }

    [ObservableProperty]
    public partial bool EnableInfo { get; set; }

    [ObservableProperty]
    public partial bool EnableWarn { get; set; }

    [ObservableProperty]
    public partial bool EnableError { get; set; }

    [ObservableProperty]
    public partial bool EnableTrace { get; set; }

    [ObservableProperty]
    public partial bool EnableGuest { get; set; }

    [ObservableProperty]
    public partial bool EnableFsAccessLog { get; set; }

    [ObservableProperty]
    public partial bool EnableDebug { get; set; }

    [ObservableProperty]
    public partial bool IsOpenAlEnabled { get; set; }

    [ObservableProperty]
    public partial bool IsSoundIoEnabled { get; set; }

    [ObservableProperty]
    public partial bool IsSDL2Enabled { get; set; }

    public bool IsCustomResolutionScaleActive => _resolutionScale == 4;
    public bool IsScalingFilterActive => _scalingFilter == (int)Configuration.ScalingFilter.Fsr;

    public bool IsVulkanSelected => GraphicsBackendIndex == 0;

    [ObservableProperty]
    public partial bool UseHypervisor { get; set; }

    [ObservableProperty]
    public partial string TimeZone { get; set; }

    [ObservableProperty]
    public partial string ShaderDumpPath { get; set; }

    [ObservableProperty]
    public partial int Language { get; set; }

    [ObservableProperty]
    public partial int Region { get; set; }

    [ObservableProperty]
    public partial int FsGlobalAccessLogMode { get; set; }

    [ObservableProperty]
    public partial int AudioBackend { get; set; }

    [ObservableProperty]
    public partial int MaxAnisotropy { get; set; }

    [ObservableProperty]
    public partial int AspectRatio { get; set; }

    [ObservableProperty]
    public partial int AntiAliasingEffect { get; set; }

    public string ScalingFilterLevelText => ScalingFilterLevel.ToString("0");
    public int ScalingFilterLevel
    {
        get => _scalingFilterLevel;
        set
        {
            _scalingFilterLevel = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ScalingFilterLevelText));
        }
    }

    [ObservableProperty]
    public partial int OpenglDebugLevel { get; set; }

    [ObservableProperty]
    public partial int MemoryMode { get; set; }

    [ObservableProperty]
    public partial int BaseStyleIndex { get; set; }

    public int GraphicsBackendIndex
    {
        get => _graphicsBackendIndex;
        set
        {
            _graphicsBackendIndex = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsVulkanSelected));
        }
    }
    public int ScalingFilter
    {
        get => _scalingFilter;
        set
        {
            _scalingFilter = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsScalingFilterActive));
        }
    }

    [ObservableProperty]
    public partial int PreferredGpuIndex { get; set; }

    public float Volume
    {
        get => _volume;
        set
        {
            _volume = value;

            ConfigurationState.Instance.System.AudioVolume.Value = _volume / 100;

            OnPropertyChanged();
        }
    }

    public DateTimeOffset CurrentDate { get; set; }
    public TimeSpan CurrentTime { get; set; }

    internal AvaloniaList<TimeZone> TimeZones { get; set; }
    public AvaloniaList<string> GameDirectories { get; set; }
    public ObservableCollection<ComboBoxItem> AvailableGpus { get; set; }

    public AvaloniaList<string> NetworkInterfaceList
    {
        get => new(_networkInterfaces.Keys);
    }

    public HotkeyConfig KeyboardHotkey { get; set; }

    public int NetworkInterfaceIndex
    {
        get => _networkInterfaceIndex;
        set
        {
            _networkInterfaceIndex = value != -1 ? value : 0;
            ConfigurationState.Instance.Multiplayer.LanInterfaceId.Value = _networkInterfaces[NetworkInterfaceList[_networkInterfaceIndex]];
        }
    }

    public int MultiplayerModeIndex
    {
        get => _multiplayerModeIndex;
        set
        {
            _multiplayerModeIndex = value;
            ConfigurationState.Instance.Multiplayer.Mode.Value = (MultiplayerMode)_multiplayerModeIndex;
        }
    }

    public SettingsViewModel(VirtualFileSystem virtualFileSystem, ContentManager contentManager) : this()
    {
        _virtualFileSystem = virtualFileSystem;
        _contentManager = contentManager;
        if (!IsDesignMode)
        {
            Task.Run(LoadTimeZones);
        }
    }

    public SettingsViewModel()
    {
        GameDirectories = new AvaloniaList<string>();
        TimeZones = new AvaloniaList<TimeZone>();
        AvailableGpus = new ObservableCollection<ComboBoxItem>();
        _validTzRegions = new List<string>();
        _networkInterfaces = new Dictionary<string, string>();

        Task.Run(CheckSoundBackends);
        Task.Run(PopulateNetworkInterfaces);

        if (!IsDesignMode)
        {
            Task.Run(LoadAvailableGpus);
            LoadCurrentConfiguration();
        }
    }

    public async Task CheckSoundBackends()
    {
        IsOpenAlEnabled = OpenALHardwareDeviceDriver.IsSupported;
        IsSoundIoEnabled = SoundIoHardwareDeviceDriver.IsSupported;
        IsSDL2Enabled = SDL2HardwareDeviceDriver.IsSupported;

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            OnPropertyChanged(nameof(IsOpenAlEnabled));
            OnPropertyChanged(nameof(IsSoundIoEnabled));
            OnPropertyChanged(nameof(IsSDL2Enabled));
        });
    }

    private async Task LoadAvailableGpus()
    {
        AvailableGpus.Clear();

        var devices = VulkanRenderer.GetPhysicalDevices();

        if (devices.Length == 0)
        {
            IsVulkanAvailable = false;
            GraphicsBackendIndex = 1;
        }
        else
        {
            foreach (var device in devices)
            {
                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    _gpuIds.Add(device.Id);

                    AvailableGpus.Add(new ComboBoxItem { Content = $"{device.Name} {(device.IsDiscrete ? "(dGPU)" : "")}" });
                });
            }
        }

        // GPU configuration needs to be loaded during the async method or it will always return 0.
        PreferredGpuIndex = _gpuIds.Contains(ConfigurationState.Instance.Graphics.PreferredGpu) ?
                            _gpuIds.IndexOf(ConfigurationState.Instance.Graphics.PreferredGpu) : 0;

        Dispatcher.UIThread.Post(() => OnPropertyChanged(nameof(PreferredGpuIndex)));
    }

    public async Task LoadTimeZones()
    {
        _timeZoneContentManager = new TimeZoneContentManager();

        _timeZoneContentManager.InitializeInstance(_virtualFileSystem, _contentManager, IntegrityCheckLevel.None);

        foreach ((int offset, string location, string abbr) in _timeZoneContentManager.ParseTzOffsets())
        {
            int hours = Math.DivRem(offset, 3600, out int seconds);
            int minutes = Math.Abs(seconds) / 60;

            string abbr2 = abbr.StartsWith('+') || abbr.StartsWith('-') ? string.Empty : abbr;

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                TimeZones.Add(new TimeZone($"UTC{hours:+0#;-0#;+00}:{minutes:D2}", location, abbr2));

                _validTzRegions.Add(location);
            });
        }

        Dispatcher.UIThread.Post(() => OnPropertyChanged(nameof(TimeZone)));
    }

    private async Task PopulateNetworkInterfaces()
    {
        _networkInterfaces.Clear();
        _networkInterfaces.Add(LocaleManager.Instance[LocaleKeys.NetworkInterfaceDefault], "0");

        foreach (NetworkInterface networkInterface in NetworkInterface.GetAllNetworkInterfaces())
        {
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                _networkInterfaces.Add(networkInterface.Name, networkInterface.Id);
            });
        }

        // Network interface index  needs to be loaded during the async method or it will always return 0.
        NetworkInterfaceIndex = _networkInterfaces.Values.ToList().IndexOf(ConfigurationState.Instance.Multiplayer.LanInterfaceId.Value);

        Dispatcher.UIThread.Post(() => OnPropertyChanged(nameof(NetworkInterfaceIndex)));
    }

    public void ValidateAndSetTimeZone(string location)
    {
        if (_validTzRegions.Contains(location))
        {
            TimeZone = location;
        }
    }

    private void LoadCurrentConfiguration()
    {
        ConfigurationState config = ConfigurationState.Instance;

        // User Interface
        EnableDiscordIntegration = config.EnableDiscordIntegration;
        CheckUpdatesOnStart = config.CheckUpdatesOnStart;
        ShowConfirmExit = config.ShowConfirmExit;
        RememberWindowState = config.RememberWindowState;
        HideCursor = (int)config.HideCursor.Value;

        GameDirectories.Clear();
        GameDirectories.AddRange(config.UI.GameDirs.Value);

        BaseStyleIndex = config.UI.BaseStyle.Value switch
        {
            "Auto" => 0,
            "Light" => 1,
            "Dark" => 2,
            _ => 0
        };

        // Input
        EnableDockedMode = config.System.EnableDockedMode;
        EnableKeyboard = config.Hid.EnableKeyboard;
        EnableMouse = config.Hid.EnableMouse;

        // Keyboard Hotkeys
        KeyboardHotkey = new HotkeyConfig(config.Hid.Hotkeys.Value);

        // System
        Region = (int)config.System.Region.Value;
        Language = (int)config.System.Language.Value;
        TimeZone = config.System.TimeZone;

        DateTime currentHostDateTime = DateTime.Now;
        TimeSpan systemDateTimeOffset = TimeSpan.FromSeconds(config.System.SystemTimeOffset);
        DateTime currentDateTime = currentHostDateTime.Add(systemDateTimeOffset);
        CurrentDate = currentDateTime.Date;
        CurrentTime = currentDateTime.TimeOfDay;

        EnableVsync = config.Graphics.EnableVsync;
        EnableFsIntegrityChecks = config.System.EnableFsIntegrityChecks;
        ExpandDramSize = config.System.ExpandRam;
        IgnoreMissingServices = config.System.IgnoreMissingServices;

        // CPU
        EnablePptc = config.System.EnablePtc;
        MemoryMode = (int)config.System.MemoryManagerMode.Value;
        UseHypervisor = config.System.UseHypervisor;

        // Graphics
        GraphicsBackendIndex = (int)config.Graphics.GraphicsBackend.Value;
        // Physical devices are queried asynchronously hence the prefered index config value is loaded in LoadAvailableGpus().
        EnableShaderCache = config.Graphics.EnableShaderCache;
        EnableTextureRecompression = config.Graphics.EnableTextureRecompression;
        EnableMacroHLE = config.Graphics.EnableMacroHLE;
        EnableColorSpacePassthrough = config.Graphics.EnableColorSpacePassthrough;
        ResolutionScale = config.Graphics.ResScale == -1 ? 4 : config.Graphics.ResScale - 1;
        CustomResolutionScale = config.Graphics.ResScaleCustom;
        MaxAnisotropy = config.Graphics.MaxAnisotropy == -1 ? 0 : (int)(MathF.Log2(config.Graphics.MaxAnisotropy));
        AspectRatio = (int)config.Graphics.AspectRatio.Value;
        GraphicsBackendMultithreadingIndex = (int)config.Graphics.BackendThreading.Value;
        ShaderDumpPath = config.Graphics.ShadersDumpPath;
        AntiAliasingEffect = (int)config.Graphics.AntiAliasing.Value;
        ScalingFilter = (int)config.Graphics.ScalingFilter.Value;
        ScalingFilterLevel = config.Graphics.ScalingFilterLevel.Value;

        // Audio
        AudioBackend = (int)config.System.AudioBackend.Value;
        Volume = config.System.AudioVolume * 100;

        // Network
        EnableInternetAccess = config.System.EnableInternetAccess;
        // LAN interface index is loaded asynchronously in PopulateNetworkInterfaces()

        // Logging
        EnableFileLog = config.Logger.EnableFileLog;
        EnableUILog = config.Logger.EnableUILog;
        EnableStub = config.Logger.EnableStub;
        EnableInfo = config.Logger.EnableInfo;
        EnableWarn = config.Logger.EnableWarn;
        EnableError = config.Logger.EnableError;
        EnableTrace = config.Logger.EnableTrace;
        EnableGuest = config.Logger.EnableGuest;
        EnableDebug = config.Logger.EnableDebug;
        EnableFsAccessLog = config.Logger.EnableFsAccessLog;
        FsGlobalAccessLogMode = config.System.FsGlobalAccessLogMode;
        OpenglDebugLevel = (int)config.Logger.GraphicsDebugLevel.Value;

        MultiplayerModeIndex = (int)config.Multiplayer.Mode.Value;
    }

    private void ApplySettings()
    {
        var userConfigFile = AppDataManager.GetUserConfigPath();
        ConfigurationFileFormat config = ConfigurationFileFormat.Read(userConfigFile);

        // User Interface
        config.EnableDiscordIntegration = EnableDiscordIntegration;
        config.CheckUpdatesOnStart = CheckUpdatesOnStart;
        config.ShowConfirmExit = ShowConfirmExit;
        config.RememberWindowState = RememberWindowState;
        config.HideCursor = (HideCursorMode)HideCursor;

        if (DirectoryChanged)
        {
            config.GameDirs = new(GameDirectories);
        }

        config.BaseStyle = BaseStyleIndex switch
        {
            0 => "Auto",
            1 => "Light",
            2 => "Dark",
            _ => "Auto"
        };

        // Input
        config.DockedMode = EnableDockedMode;
        config.EnableKeyboard = EnableKeyboard;
        config.EnableMouse = EnableMouse;

        // Keyboard Hotkeys
        config.Hotkeys = KeyboardHotkey.GetConfig();

        // System
        config.SystemRegion = (Region)Region;
        config.SystemLanguage = (Language)Language;

        if (_validTzRegions.Contains(TimeZone))
        {
            config.SystemTimeZone = TimeZone;
        }

        config.SystemTimeOffset = Convert.ToInt64((CurrentDate.ToUnixTimeSeconds() + CurrentTime.TotalSeconds) - DateTimeOffset.Now.ToUnixTimeSeconds());
        config.EnableVsync = EnableVsync;
        config.EnableFsIntegrityChecks = EnableFsIntegrityChecks;
        config.ExpandRam = ExpandDramSize;
        config.IgnoreMissingServices = IgnoreMissingServices;

        // CPU
        config.EnablePtc = EnablePptc;
        config.MemoryManagerMode = (MemoryManagerMode)MemoryMode;
        config.UseHypervisor = UseHypervisor;

        // Graphics
        config.GraphicsBackend = (GraphicsBackend)GraphicsBackendIndex;
        config.PreferredGpu = _gpuIds.ElementAtOrDefault(PreferredGpuIndex);
        config.EnableShaderCache = EnableShaderCache;
        config.EnableTextureRecompression = EnableTextureRecompression;
        config.EnableMacroHLE = EnableMacroHLE;
        config.EnableColorSpacePassthrough = EnableColorSpacePassthrough;
        config.ResScale = ResolutionScale == 4 ? -1 : ResolutionScale + 1;
        config.ResScaleCustom = CustomResolutionScale;
        config.MaxAnisotropy = MaxAnisotropy == 0 ? -1 : MathF.Pow(2, MaxAnisotropy);
        config.AspectRatio = (AspectRatio)AspectRatio;
        config.AntiAliasing = (AntiAliasing)AntiAliasingEffect;
        config.ScalingFilter = (ScalingFilter)ScalingFilter;
        config.ScalingFilterLevel = ScalingFilterLevel;
        config.BackendThreading = (BackendThreading)GraphicsBackendMultithreadingIndex;
        config.GraphicsShadersDumpPath = ShaderDumpPath;

        // Audio
        config.AudioBackend = (AudioBackend)AudioBackend;
        config.AudioVolume = Volume / 100;

        // Network
        config.EnableInternetAccess = EnableInternetAccess;

        // Logging
        config.EnableFileLog = EnableFileLog;
        config.EnableUILog = EnableUILog;
        config.LoggingEnableStub = EnableStub;
        config.LoggingEnableInfo = EnableInfo;
        config.LoggingEnableWarn = EnableWarn;
        config.LoggingEnableError = EnableError;
        config.LoggingEnableTrace = EnableTrace;
        config.LoggingEnableGuest = EnableGuest;
        config.LoggingEnableDebug = EnableDebug;
        config.LoggingEnableFsAccessLog = EnableFsAccessLog;
        config.FsGlobalAccessLogMode = FsGlobalAccessLogMode;
        config.LoggingGraphicsDebugLevel = (GraphicsDebugLevel)OpenglDebugLevel;

        config.MultiplayerLanInterfaceId = _networkInterfaces[NetworkInterfaceList[NetworkInterfaceIndex]];
        config.MultiplayerMode = (MultiplayerMode)MultiplayerModeIndex;

        MainWindow.UpdateGraphicsConfig();

        config.Save(userConfigFile);
        DirectoryChanged = false;
    }

    public void OkButton()
    {
        SaveSettingsEvent?.Invoke();

        ApplySettings();

        CloseWindow?.Invoke();
    }

    public void CancelButton()
    {
        CloseWindow?.Invoke();
    }
}