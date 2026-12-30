using Avalonia.Controls;
using Hyjinx.Ava.UI.ViewModels.Input;

namespace Hyjinx.Ava.UI.Views.Input;

public partial class InputView : UserControl
{
    private InputViewModel ViewModel { get; set; }

    public InputView()
    {
        DataContext = ViewModel = new InputViewModel(this);

        InitializeComponent();
    }

    public void Dispose()
    {
        ViewModel.Dispose();
    }

    private void ProfileBox_TextSubmitted(FluentAvalonia.UI.Controls.FAComboBox sender, FluentAvalonia.UI.Controls.FAComboBoxTextSubmittedEventArgs args)
    {
        ViewModel.CustomProfileName = args.Text;
    }
}