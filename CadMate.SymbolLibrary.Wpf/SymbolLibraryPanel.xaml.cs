using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using CadMate.SymbolLibrary.Contracts;
using CadMate.SymbolLibrary.Wpf.ViewModels;

namespace CadMate.SymbolLibrary.Wpf;

public partial class SymbolLibraryPanel : UserControl
{
    public static readonly DependencyProperty SymbolFolderProperty = DependencyProperty.Register(
        nameof(SymbolFolder), typeof(string), typeof(SymbolLibraryPanel),
        new PropertyMetadata(null, OnSymbolFolderChanged));

    private bool _askedOnce;
    private Point _dragStart;
    private SymbolItemViewModel? _dragItem;

    public SymbolLibraryPanel()
    {
        InitializeComponent();
        ViewModel = new SymbolPanelViewModel();
        DataContext = ViewModel;
        Loaded += OnLoaded;
    }

    public SymbolPanelViewModel ViewModel { get; }

    public string? SymbolFolder
    {
        get => (string?)GetValue(SymbolFolderProperty);
        set => SetValue(SymbolFolderProperty, value);
    }

    private static void OnSymbolFolderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SymbolLibraryPanel panel && e.NewValue is string folder && Directory.Exists(folder))
            _ = panel.ViewModel.LoadAsync(folder);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_askedOnce) return;
        _askedOnce = true;
        if (string.IsNullOrEmpty(SymbolFolder)) BrowseForFolder();
    }

    private void Browse_Click(object sender, RoutedEventArgs e) => BrowseForFolder();

    private void BrowseForFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Select the folder that contains the DXF symbols" };
        if (!string.IsNullOrEmpty(SymbolFolder) && Directory.Exists(SymbolFolder))
            dialog.InitialDirectory = SymbolFolder;

        if (dialog.ShowDialog() != true) return;

        if (string.Equals(dialog.FolderName, SymbolFolder, StringComparison.OrdinalIgnoreCase))
            _ = ViewModel.LoadAsync(dialog.FolderName);
        else
            SymbolFolder = dialog.FolderName;
    }


    private void Items_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStart = e.GetPosition(null);
        _dragItem = FindItem(e.OriginalSource);
    }

    private void Items_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed) { _dragItem = null; return; }
        if (_dragItem == null) return;

        var pos = e.GetPosition(null);
        if (Math.Abs(pos.X - _dragStart.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(pos.Y - _dragStart.Y) < SystemParameters.MinimumVerticalDragDistance)
            return;

        var item = _dragItem;
        _dragItem = null;

        var data = new DataObject();
        data.SetData(SymbolDragFormat.Name, item.Placement);
        DragDrop.DoDragDrop((DependencyObject)sender, data, DragDropEffects.Copy);
    }

    private static SymbolItemViewModel? FindItem(object source)
    {
        var d = source as DependencyObject;
        while (d != null)
        {
            if (d is FrameworkElement fe && fe.DataContext is SymbolItemViewModel vm) return vm;
            d = d is Visual || d is System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(d)
                : LogicalTreeHelper.GetParent(d);
        }
        return null;
    }
}