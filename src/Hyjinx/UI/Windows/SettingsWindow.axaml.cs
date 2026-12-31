using Avalonia.Controls;
using Avalonia.Data;
using FluentAvalonia.UI.Controls;
using Hyjinx.Ava.Localization;
using Hyjinx.Ava.UI.ViewModels;
using Hyjinx.Ava.UI.Views.Settings;
using Hyjinx.HLE.FileSystem;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Hyjinx.Ava.UI.Windows;

public partial class SettingsWindow : StyleableWindow
{
    private const string InputPageTag = "InputPage";

    private readonly Dictionary<string, UserControl> _navigationCache = new();

    internal SettingsViewModel ViewModel { get; set; }

    public SettingsWindow(VirtualFileSystem virtualFileSystem, ContentManager contentManager)
    {
        Title = $"Hyjinx - {LocaleManager.Instance[LocaleKeys.Settings]}";
        DataContext = ViewModel = new SettingsViewModel(virtualFileSystem, contentManager);

        InitializeComponent();
    }

    public SettingsWindow()
    {
        DataContext = ViewModel = new SettingsViewModel();

        InitializeComponent();
    }

    public void NavigateToInputPage()
    {
        NavPanel.SelectedItem = NavPanel.MenuItems.OfType<FANavigationViewItem>().SingleOrDefault(o => o.Tag is string tag && tag == InputPageTag);
    }

    private void NavPanel_SelectionChanged(object sender, FANavigationViewSelectionChangedEventArgs e)
    {
        if (!(e.SelectedItem is FANavigationViewItem navItem) || navItem.Tag is null)
        {
            return;
        }

        var tag = navItem.Tag.ToString()!;
        if (!_navigationCache.TryGetValue(tag, out var content))
        {
            content = tag switch
            {
                "UiPage" => new SettingsUiView { ViewModel = ViewModel },
                InputPageTag => CreateSettingsInputView(),
                "HotkeysPage" => new SettingsHotkeysView(),
                "SystemPage" => new SettingsSystemView { ViewModel = ViewModel },
                "CpuPage" => new SettingsCPUView(),
                "GraphicsPage" => new SettingsGraphicsView(),
                "AudioPage" => new SettingsAudioView(),
                "NetworkPage" => new SettingsNetworkView(),
                "LoggingPage" => new SettingsLoggingView(),
                _ => throw new NotImplementedException($"The tag '{tag}' has not been implemented.")
            };

            _navigationCache.Add(tag, content);
        }

        NavPanel.Content = content;
    }

    private SettingsInputView CreateSettingsInputView()
    {
        SettingsInputView view = new();

        view.Bind(SettingsInputView.ProfileNameProperty,
            new Binding
            {
                Path = nameof(ViewModel.ProfileName),
                Source = ViewModel,
                Mode = BindingMode.TwoWay,
            });

        if (string.IsNullOrEmpty(view.ProfileName))
        {
            view.LoadDefaultProfile();
        }

        return view;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        foreach (var view in _navigationCache.Values)
        {
            if (view is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        base.OnClosing(e);
    }

    private void OkButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        ViewModel.SaveChanges();
        Close();
    }

    private void CancelButton_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        Close();
    }
}