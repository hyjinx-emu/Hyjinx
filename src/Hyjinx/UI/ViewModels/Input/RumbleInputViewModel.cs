using CommunityToolkit.Mvvm.ComponentModel;

namespace Hyjinx.Ava.UI.ViewModels.Input;

public partial class RumbleInputViewModel : BaseModel
{
    [ObservableProperty]
    public partial float StrongRumble { get; set; }

    [ObservableProperty]
    public partial float WeakRumble { get; set; }
}