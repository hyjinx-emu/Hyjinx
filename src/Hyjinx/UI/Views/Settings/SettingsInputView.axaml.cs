using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Hyjinx.Ava.UI.Views.Input;

namespace Hyjinx.Ava.UI.Views.Settings;

public partial class SettingsInputView : UserControl
{
    public static readonly StyledProperty<string?> ProfileNameProperty =
       AvaloniaProperty.Register<SettingsInputView, string?>(
           nameof(ProfileName),
           defaultBindingMode: BindingMode.TwoWay);

    /// <summary>
    /// The profile name which is active.
    /// </summary>
    public string? ProfileName
    {
        get => GetValue(ProfileNameProperty);
        set => SetValue(ProfileNameProperty, value);
    }

    public SettingsInputView()
    {
        InitializeComponent();
    }

    public void LoadDefaultProfile()
    {
        InputView.LoadDefaultProfile();
    }

    public void Dispose()
    {
        InputView.Dispose();
    }
}