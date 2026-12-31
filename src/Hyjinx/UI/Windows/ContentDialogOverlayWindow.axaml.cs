using Avalonia.Controls;
using Avalonia.Media;

namespace Hyjinx.Ava.UI.Windows;

public partial class ContentDialogOverlayWindow : Window
{
    public ContentDialogOverlayWindow()
    {
        InitializeComponent();

        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        WindowStartupLocation = WindowStartupLocation.Manual;
        WindowDecorations = WindowDecorations.None;
        ExtendClientAreaTitleBarHeightHint = 0;
        Background = Brushes.Transparent;
        CanResize = false;
    }
}