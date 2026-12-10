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
    private readonly List<string> _gpuIds = new();
    private int _graphicsBackendIndex;
    private int _scalingFilter;
    private int _scalingFilterLevel;

    public event Action CloseWindow;
    public event Action SaveSettingsEvent;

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

            if (_graphicsBackendMultithreadingIndex != (int)CurrentConfig.BackendThreading)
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

    [ObservableProperty]
    public partial float Volume { get; set; }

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

    [ObservableProperty]
    public partial int NetworkInterfaceIndex { get; set; }

    [ObservableProperty]
    public partial int MultiplayerModeIndex { get; set; }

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
        PreferredGpuIndex = _gpuIds.Contains(CurrentConfig.PreferredGpu) ?
                            _gpuIds.IndexOf(CurrentConfig.PreferredGpu) : 0;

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
        NetworkInterfaceIndex = _networkInterfaces.Values.ToList().IndexOf(CurrentConfig.MultiplayerLanInterfaceId);

        Dispatcher.UIThread.Post(() => OnPropertyChanged(nameof(NetworkInterfaceIndex)));
    }

    public void ValidateAndSetTimeZone(string location)
    {
        if (_validTzRegions.Contains(location))
        {
            TimeZone = location;
        }
    }

    private string CurrentConfigFilePath { get; set; }
    private ConfigurationFileFormat CurrentConfig { get; set; }

    private void LoadCurrentConfiguration()
    {
        CurrentConfigFilePath = AppDataManager.GetUserConfigPath();
        CurrentConfig = ConfigurationFileFormat.Read(CurrentConfigFilePath);

        // User Interface
        EnableDiscordIntegration = CurrentConfig.EnableDiscordIntegration;
        CheckUpdatesOnStart = CurrentConfig.CheckUpdatesOnStart;
        ShowConfirmExit = CurrentConfig.ShowConfirmExit;
        RememberWindowState = CurrentConfig.RememberWindowState;
        HideCursor = (int)CurrentConfig.HideCursor;

        GameDirectories.Clear();
        GameDirectories.AddRange(CurrentConfig.GameDirs);

        BaseStyleIndex = CurrentConfig.BaseStyle switch
        {
            "Auto" => 0,
            "Light" => 1,
            "Dark" => 2,
            _ => 0
        };

        // Input
        EnableDockedMode = CurrentConfig.DockedMode;
        EnableKeyboard = CurrentConfig.EnableKeyboard;
        EnableMouse = CurrentConfig.EnableMouse;

        // Keyboard Hotkeys
        KeyboardHotkey = new HotkeyConfig(CurrentConfig.Hotkeys);

        // System
        Region = (int)CurrentConfig.SystemRegion;
        Language = (int)CurrentConfig.SystemLanguage;
        TimeZone = CurrentConfig.SystemTimeZone;

        TimeSpan systemDateTimeOffset = TimeSpan.FromSeconds(CurrentConfig.SystemTimeOffset);
        DateTime currentDateTime = DateTime.Now.Add(systemDateTimeOffset);
        CurrentDate = currentDateTime.Date;
        CurrentTime = currentDateTime.TimeOfDay;

        EnableVsync = CurrentConfig.EnableVsync;
        EnableFsIntegrityChecks = CurrentConfig.EnableFsIntegrityChecks;
        ExpandDramSize = CurrentConfig.ExpandRam;
        IgnoreMissingServices = CurrentConfig.IgnoreMissingServices;

        // CPU
        EnablePptc = CurrentConfig.EnablePtc;
        MemoryMode = (int)CurrentConfig.MemoryManagerMode;
        UseHypervisor = CurrentConfig.UseHypervisor;

        // Graphics
        GraphicsBackendIndex = (int)CurrentConfig.GraphicsBackend;
        // Physical devices are queried asynchronously hence the prefered index config value is loaded in LoadAvailableGpus().
        EnableShaderCache = CurrentConfig.EnableShaderCache;
        EnableTextureRecompression = CurrentConfig.EnableTextureRecompression;
        EnableMacroHLE = CurrentConfig.EnableMacroHLE;
        EnableColorSpacePassthrough = CurrentConfig.EnableColorSpacePassthrough;
        ResolutionScale = CurrentConfig.ResScale == -1 ? 4 : CurrentConfig.ResScale - 1;
        CustomResolutionScale = CurrentConfig.ResScaleCustom;
        MaxAnisotropy = CurrentConfig.MaxAnisotropy == -1 ? 0 : (int)(MathF.Log2(CurrentConfig.MaxAnisotropy));
        AspectRatio = (int)CurrentConfig.AspectRatio;
        GraphicsBackendMultithreadingIndex = (int)CurrentConfig.BackendThreading;
        ShaderDumpPath = CurrentConfig.GraphicsShadersDumpPath;
        AntiAliasingEffect = (int)CurrentConfig.AntiAliasing;
        ScalingFilter = (int)CurrentConfig.ScalingFilter;
        ScalingFilterLevel = CurrentConfig.ScalingFilterLevel;

        // Audio
        AudioBackend = (int)CurrentConfig.AudioBackend;
        Volume = CurrentConfig.AudioVolume * 100;

        // Network
        EnableInternetAccess = CurrentConfig.EnableInternetAccess;
        // LAN interface index is loaded asynchronously in PopulateNetworkInterfaces()

        // Logging
        EnableFileLog = CurrentConfig.EnableFileLog;
        EnableUILog = CurrentConfig.EnableUILog;
        EnableStub = CurrentConfig.LoggingEnableStub;
        EnableInfo = CurrentConfig.LoggingEnableInfo;
        EnableWarn = CurrentConfig.LoggingEnableWarn;
        EnableError = CurrentConfig.LoggingEnableError;
        EnableTrace = CurrentConfig.LoggingEnableTrace;
        EnableGuest = CurrentConfig.LoggingEnableGuest;
        EnableDebug = CurrentConfig.LoggingEnableDebug;
        EnableFsAccessLog = CurrentConfig.LoggingEnableFsAccessLog;
        FsGlobalAccessLogMode = CurrentConfig.FsGlobalAccessLogMode;
        OpenglDebugLevel = (int)CurrentConfig.LoggingGraphicsDebugLevel;

        MultiplayerModeIndex = (int)CurrentConfig.MultiplayerMode;
    }

    private void ApplySettings()
    {
        // User Interface
        CurrentConfig.EnableDiscordIntegration = EnableDiscordIntegration;
        CurrentConfig.CheckUpdatesOnStart = CheckUpdatesOnStart;
        CurrentConfig.ShowConfirmExit = ShowConfirmExit;
        CurrentConfig.RememberWindowState = RememberWindowState;
        CurrentConfig.HideCursor = (HideCursorMode)HideCursor;

        if (DirectoryChanged)
        {
            CurrentConfig.GameDirs = new(GameDirectories);
        }

        CurrentConfig.BaseStyle = BaseStyleIndex switch
        {
            0 => "Auto",
            1 => "Light",
            2 => "Dark",
            _ => "Auto"
        };

        // Input
        CurrentConfig.DockedMode = EnableDockedMode;
        CurrentConfig.EnableKeyboard = EnableKeyboard;
        CurrentConfig.EnableMouse = EnableMouse;

        // Keyboard Hotkeys
        CurrentConfig.Hotkeys = KeyboardHotkey.GetConfig();

        // System
        CurrentConfig.SystemRegion = (Region)Region;
        CurrentConfig.SystemLanguage = (Language)Language;

        if (_validTzRegions.Contains(TimeZone))
        {
            CurrentConfig.SystemTimeZone = TimeZone;
        }

        CurrentConfig.SystemTimeOffset = Convert.ToInt64((CurrentDate.ToUnixTimeSeconds() + CurrentTime.TotalSeconds) - DateTimeOffset.Now.ToUnixTimeSeconds());
        CurrentConfig.EnableVsync = EnableVsync;
        CurrentConfig.EnableFsIntegrityChecks = EnableFsIntegrityChecks;
        CurrentConfig.ExpandRam = ExpandDramSize;
        CurrentConfig.IgnoreMissingServices = IgnoreMissingServices;

        // CPU
        CurrentConfig.EnablePtc = EnablePptc;
        CurrentConfig.MemoryManagerMode = (MemoryManagerMode)MemoryMode;
        CurrentConfig.UseHypervisor = UseHypervisor;

        // Graphics
        CurrentConfig.GraphicsBackend = (GraphicsBackend)GraphicsBackendIndex;
        CurrentConfig.PreferredGpu = _gpuIds.ElementAtOrDefault(PreferredGpuIndex);
        CurrentConfig.EnableShaderCache = EnableShaderCache;
        CurrentConfig.EnableTextureRecompression = EnableTextureRecompression;
        CurrentConfig.EnableMacroHLE = EnableMacroHLE;
        CurrentConfig.EnableColorSpacePassthrough = EnableColorSpacePassthrough;
        CurrentConfig.ResScale = ResolutionScale == 4 ? -1 : ResolutionScale + 1;
        CurrentConfig.ResScaleCustom = CustomResolutionScale;
        CurrentConfig.MaxAnisotropy = MaxAnisotropy == 0 ? -1 : MathF.Pow(2, MaxAnisotropy);
        CurrentConfig.AspectRatio = (AspectRatio)AspectRatio;
        CurrentConfig.AntiAliasing = (AntiAliasing)AntiAliasingEffect;
        CurrentConfig.ScalingFilter = (ScalingFilter)ScalingFilter;
        CurrentConfig.ScalingFilterLevel = ScalingFilterLevel;
        CurrentConfig.BackendThreading = (BackendThreading)GraphicsBackendMultithreadingIndex;
        CurrentConfig.GraphicsShadersDumpPath = ShaderDumpPath;

        // Audio
        CurrentConfig.AudioBackend = (AudioBackend)AudioBackend;
        CurrentConfig.AudioVolume = Volume / 100;

        // Network
        CurrentConfig.EnableInternetAccess = EnableInternetAccess;

        // Logging
        CurrentConfig.EnableFileLog = EnableFileLog;
        CurrentConfig.EnableUILog = EnableUILog;
        CurrentConfig.LoggingEnableStub = EnableStub;
        CurrentConfig.LoggingEnableInfo = EnableInfo;
        CurrentConfig.LoggingEnableWarn = EnableWarn;
        CurrentConfig.LoggingEnableError = EnableError;
        CurrentConfig.LoggingEnableTrace = EnableTrace;
        CurrentConfig.LoggingEnableGuest = EnableGuest;
        CurrentConfig.LoggingEnableDebug = EnableDebug;
        CurrentConfig.LoggingEnableFsAccessLog = EnableFsAccessLog;
        CurrentConfig.FsGlobalAccessLogMode = FsGlobalAccessLogMode;
        CurrentConfig.LoggingGraphicsDebugLevel = (GraphicsDebugLevel)OpenglDebugLevel;

        CurrentConfig.MultiplayerLanInterfaceId = _networkInterfaces[NetworkInterfaceList[NetworkInterfaceIndex]];
        CurrentConfig.MultiplayerMode = (MultiplayerMode)MultiplayerModeIndex;

        MainWindow.UpdateGraphicsConfig();

        CurrentConfig.Save(CurrentConfigFilePath);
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