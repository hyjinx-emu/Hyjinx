using CommunityToolkit.Mvvm.ComponentModel;
using Hyjinx.Ava.UI.Models;
using System.Diagnostics;

namespace Hyjinx.Ava.UI.ViewModels.Input;

/// <summary>
/// Represents the input configuration for a specific player.
/// </summary>
[DebuggerDisplay("PlayerId={Player.Id}, Device={Device?.Type}")]
public partial class PlayerInputViewModel : BaseModel
{
    /// <summary>
    /// The player.
    /// </summary>
    public required PlayerModel Player { get; init; }

    private DeviceModel? _device;

    /// <summary>
    /// The device selected for the player.
    /// </summary>
    public required DeviceModel? Device
    {
        get => _device;
        set
        {
            OnPropertyChanging();
            _device = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsController));
            OnPropertyChanged(nameof(IsKeyboard));
            OnPropertyChanged(nameof(ConfigViewModel));
        }
    }

    /// <summary>
    /// The view model used to configure the input.
    /// </summary>
    public BaseModel? ConfigViewModel => Device?.Type switch
    {
        DeviceType.Keyboard => KeyboardConfig,
        DeviceType.Controller => ControllerConfig,
        _ => null
    };

    /// <summary>
    /// Identifies whether the device selected is a controller.
    /// </summary>
    public bool IsController => Device?.Type == DeviceType.Controller;

    /// <summary>
    /// Identifies whether the device selected is a keyboard.
    /// </summary>
    public bool IsKeyboard => Device?.Type == DeviceType.Keyboard;

    /// <summary>
    /// The controller type selected for the player.
    /// </summary>
    [ObservableProperty]
    public partial ControllerModel? Controller { get; set; }

    /// <summary>
    /// The player keyboard configuration.
    /// </summary>
    [ObservableProperty]
    public partial KeyboardInputViewModel KeyboardConfig { get; set; }

    /// <summary>
    /// The player controller configuration.
    /// </summary>
    [ObservableProperty]
    public partial ControllerInputViewModel ControllerConfig { get; set; }
}