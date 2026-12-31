using Avalonia.Controls;
using Avalonia.Interactivity;
using FluentAvalonia.UI.Controls;
using FluentAvalonia.UI.Navigation;
using Hyjinx.Ava.Localization;
using Hyjinx.Ava.UI.Controls;

namespace Hyjinx.Ava.UI.Views.User;

public partial class UserRecovererView : UserControl
{
    private NavigationDialogHost _parent;

    public UserRecovererView()
    {
        InitializeComponent();
        AddHandler(FAFrame.NavigatedToEvent, (s, e) =>
        {
            NavigatedTo(e);
        }, RoutingStrategies.Direct);
    }

    private void NavigatedTo(FANavigationEventArgs arg)
    {
        if (!Design.IsDesignMode)
        {
            switch (arg.NavigationMode)
            {
                case FANavigationMode.New:
                    var parent = (NavigationDialogHost)arg.Parameter;

                    _parent = parent;

                    ((FAContentDialog)_parent.Parent).Title = $"{LocaleManager.Instance[LocaleKeys.UserProfileWindowTitle]} - {LocaleManager.Instance[LocaleKeys.UserProfilesRecoverHeading]}";

                    break;
            }
        }
    }

    private void GoBack(object sender, RoutedEventArgs e)
    {
        _parent?.GoBack();
    }

    private void Recover(object sender, RoutedEventArgs e)
    {
        _parent?.RecoverLostAccounts();
    }
}