using Avalonia.Controls;

namespace Hyjinx.Ava.UI.Controls;

public partial class UpdateWaitWindow : Window
{
    public UpdateWaitWindow(string primaryText, string secondaryText) : this()
    {
        PrimaryText.Text = primaryText;
        SecondaryText.Text = secondaryText;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        WindowDecorations = WindowDecorations.None;
        ShowInTaskbar = false;
    }

    public UpdateWaitWindow()
    {
        InitializeComponent();
    }
}