using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Hyjinx.Ava.UI.ViewModels.Input;
using System;
using System.ComponentModel;

namespace Hyjinx.Ava.UI.Views.Input;

public partial class InputView : UserControl, IDisposable
{
    public static readonly StyledProperty<string?> ProfileNameProperty =
        AvaloniaProperty.Register<InputView, string?>(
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

    private InputViewModel ViewModel { get; set; }

    public InputView()
    {
        DataContext = ViewModel = new InputViewModel(this);
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;

        InitializeComponent();
    }

    ~InputView()
    {
        Dispose(false);
    }

    public void LoadDefaultProfile()
    {
        ViewModel.LoadDefaultProfile();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == ProfileNameProperty)
        {
            var newValue = change.GetNewValue<string?>();
            if (!string.Equals(ViewModel.ProfileName, newValue, System.StringComparison.CurrentCulture))
            {
                ViewModel.ProfileName = newValue;
            }
        }

        base.OnPropertyChanged(change);
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel.ProfileName))
        {
            var newValue = ViewModel.ProfileName;
            if (!string.Equals(ProfileName, newValue, System.StringComparison.CurrentCulture))
            {
                ProfileName = newValue;
            }
        }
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
            ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
            ViewModel.Dispose();
        }
    }

    private void ProfileBox_TextSubmitted(FluentAvalonia.UI.Controls.FAComboBox sender, FluentAvalonia.UI.Controls.FAComboBoxTextSubmittedEventArgs args)
    {
        ViewModel.CustomProfileName = args.Text;
    }
}