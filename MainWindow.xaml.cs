using System.Windows;
using FluentRepoInfo.ViewModels;

namespace FluentRepoInfo;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    public MainWindow()
    {
        _vm = new MainViewModel();
        DataContext = _vm;
        InitializeComponent();
        _vm.SettingsChanged += OnSettingsChanged;
    }

    protected override void OnDragEnter(System.Windows.DragEventArgs e)
    {
        base.OnDragEnter(e);
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop)) { e.Effects = System.Windows.DragDropEffects.Copy; e.Handled = true; }
    }

    protected override void OnDragOver(System.Windows.DragEventArgs e)
    {
        base.OnDragOver(e);
        if (e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop)) { e.Effects = System.Windows.DragDropEffects.Copy; e.Handled = true; }
    }

    protected override void OnDrop(System.Windows.DragEventArgs e)
    {
        base.OnDrop(e);
        if (!e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop)) return;
        var paths = (string[]?)e.Data.GetData(System.Windows.DataFormats.FileDrop);
        if (paths is null) return;
        foreach (var path in paths)
        {
            if (System.IO.Directory.Exists(path))
                _vm.AddRepoByPath(path);
        }
    }

    private void OnSettingsChanged(object? sender, EventArgs e)
    {
        var settingsWindow = new SettingsWindow(_vm.Settings, _vm.Resolver) { Owner = this };
        if (settingsWindow.ShowDialog() == true)
            _vm.ApplySettings();
    }
}
