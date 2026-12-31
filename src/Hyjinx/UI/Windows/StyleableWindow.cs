using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Hyjinx.Ava.Localization;

namespace Hyjinx.Ava.UI.Windows;

public class StyleableWindow : Window
{
    public Bitmap IconImage { get; set; }

    public StyleableWindow()
    {
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.None };

        LocaleManager.Instance.LocaleChanged += LocaleChanged;
        LocaleChanged();
    }

    private void LocaleChanged()
    {
        FlowDirection = LocaleManager.Instance.IsRTL() ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        WindowDecorations = WindowDecorations.Full;
    }
}