using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Hyjinx.Ava.Configuration;
using Hyjinx.Ava.UI.Windows;
using Hyjinx.HLE.HOS;
using Hyjinx.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using System;

namespace Hyjinx.Ava.UI.Views.Main;

internal partial class MainStatusBarView : UserControl
{
    public MainWindow Window;

    public MainStatusBarView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        if (TopLevel.GetTopLevel(this) is MainWindow window)
        {
            Window = window;
        }

        DataContext = Window.ViewModel;
    }

    private void VsyncStatus_PointerReleased(object sender, PointerReleasedEventArgs e)
    {
        Window.ViewModel.AppHost.ToggleVSync();

        Logger.DefaultLogger.LogInformation(new EventId((int)LogClass.Application, nameof(LogClass.Application)),
            "VSync toggled to: {enableDeviceVsync}", Window.ViewModel.AppHost.Device.EnableDeviceVsync);
    }

    private void DockedStatus_PointerReleased(object sender, PointerReleasedEventArgs e)
    {
        Window.ViewModel.ToggleDockedMode();

        Logger.DefaultLogger.LogInformation(new EventId((int)LogClass.Application, nameof(LogClass.Application)),
            "Docked mode toggled to: {EnableDockedMode}", Window.ViewModel.DockedMode ? "On" : "Off");
    }

    private void AspectRatioStatus_OnClick(object sender, RoutedEventArgs e)
    {
        AspectRatio aspectRatio = Window.ViewModel.AppHost?.Device.Configuration.AspectRatio ?? Window.ViewModel.Options.CurrentValue.AspectRatio;
        var nextValue = (int)aspectRatio + 1 > Enum.GetNames(typeof(AspectRatio)).Length - 1 ? AspectRatio.Fixed4x3 : aspectRatio + 1;

        Window.ViewModel.SetAspectRatio(nextValue);
    }

    private void Refresh_OnClick(object sender, RoutedEventArgs e)
    {
        Window.LoadApplications();
    }

    private void VolumeStatus_OnPointerWheelChanged(object sender, PointerWheelEventArgs e)
    {
        // Change the volume by 5% at a time
        float newValue = Window.ViewModel.Volume + (float)e.Delta.Y * 0.05f;

        Window.ViewModel.Volume = newValue switch
        {
            < 0 => 0,
            > 1 => 1,
            _ => newValue,
        };

        e.Handled = true;
    }
}