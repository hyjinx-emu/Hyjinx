using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Hyjinx.Ava.UI.Views.Input;
using System;

namespace Hyjinx.Ava.UI.Views.Settings;

public partial class SettingsInputView : UserControl, IDisposable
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

    ~SettingsInputView()
    {
        Dispose(false);
    }

    public void LoadDefaultProfile()
    {
        InputView.LoadDefaultProfile();
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            InputView.Dispose();
        }
    }
}