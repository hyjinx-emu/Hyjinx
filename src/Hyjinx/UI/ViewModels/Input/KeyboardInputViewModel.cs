using Avalonia.Svg.Skia;
using CommunityToolkit.Mvvm.ComponentModel;
using Hyjinx.Ava.UI.Models.Input;

namespace Hyjinx.Ava.UI.ViewModels.Input;

public partial class KeyboardInputViewModel : BaseModel
{
    [ObservableProperty]
    public partial KeyboardInputConfig Config { get; set; }
    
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

    public KeyboardInputViewModel(InputViewModel model, KeyboardInputConfig config)
    {
        ParentModel = model;
        model.NotifyChangesEvent += OnParentModelChanged;
        OnParentModelChanged();
        Config = config;
    }

    public void OnParentModelChanged()
    {
        IsLeft = ParentModel.IsLeft;
        IsRight = ParentModel.IsRight;
        Image = ParentModel.Image;
    }
}