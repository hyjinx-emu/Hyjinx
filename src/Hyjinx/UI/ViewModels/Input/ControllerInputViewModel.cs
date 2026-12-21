using Avalonia.Svg.Skia;
using CommunityToolkit.Mvvm.ComponentModel;
using Hyjinx.Ava.UI.Models.Input;
using Hyjinx.Ava.UI.Views.Input;

namespace Hyjinx.Ava.UI.ViewModels.Input;

public partial class ControllerInputViewModel : BaseModel
{
    [ObservableProperty]
    public partial GamepadInputConfig Config { get; set; }

    private bool _isLeft;

    public bool IsLeft
    {
        get => _isLeft;
        set
        {
            _isLeft = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSides));
        }
    }

    private bool _isRight;

    public bool IsRight
    {
        get => _isRight;
        set
        {
            _isRight = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSides));
        }
    }

    public bool HasSides => IsLeft ^ IsRight;

    [ObservableProperty]
    public partial SvgImage Image { get; set; }

    public readonly InputViewModel ParentModel;

    public ControllerInputViewModel(InputViewModel model, GamepadInputConfig config)
    {
        ParentModel = model;
        model.NotifyChangesEvent += OnParentModelChanged;
        OnParentModelChanged();
        Config = config;
    }

    public async void ShowMotionConfig()
    {
        await MotionInputView.Show(this);
    }

    public async void ShowRumbleConfig()
    {
        await RumbleInputView.Show(this);
    }

    public void OnParentModelChanged()
    {
        IsLeft = ParentModel.IsLeft;
        IsRight = ParentModel.IsRight;
        Image = ParentModel.Image;
    }
}