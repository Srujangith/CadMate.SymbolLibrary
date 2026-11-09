using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CadMate.SymbolLibrary.Core.Catalog;
using CadMate.SymbolLibrary.Wpf.Rendering;

namespace CadMate.SymbolLibrary.Wpf.ViewModels;

public partial class SymbolPanelViewModel : ObservableObject
{
    private List<SymbolItemViewModel> _all = new();
    private int _skipped;

    public ObservableCollection<SymbolItemViewModel> Symbols { get; } = new();

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private string _status = "Choose a symbol folder to begin.";

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    public async Task LoadAsync(string folder)
    {
        Status = "Loading symbols...";
        try
        {
            // DXF parsing has no UI dependency, so it runs off the UI thread.
            var scan = await Task.Run(() => SymbolCatalog.Scan(folder));
            var errors = new List<string>(scan.Errors);

            var items = new List<SymbolItemViewModel>();
            foreach (var entry in scan.Entries)
            {
                try
                {
                    var rendered = GeometryBuilder.Build(entry.Drawing);
                    items.Add(new SymbolItemViewModel(entry.Info, ThumbnailRenderer.Create(rendered)));
                }
                catch (Exception ex)
                {
                    errors.Add($"{entry.Info.SymbolId}: {ex.Message}");
                }
            }

            foreach (var error in errors)
                Debug.WriteLine("Symbol skipped: " + error);

            _skipped = errors.Count;
            _all = items;
            ApplyFilter();
        }
        catch (Exception ex)
        {
            Status = "Could not load symbols: " + ex.Message;
        }
    }

    private void ApplyFilter()
    {
        Symbols.Clear();
        foreach (var item in _all)
            if (SymbolSearch.Matches(item.Name, SearchText))
                Symbols.Add(item);

        string skipped = _skipped > 0 ? $"  ({_skipped} file(s) skipped, see Output window)" : "";

        Status = _all.Count == 0
            ? "No symbols found in the selected folder." + skipped
            : string.IsNullOrWhiteSpace(SearchText)
                ? $"{_all.Count} symbols" + skipped
                : $"{Symbols.Count} of {_all.Count} symbols" + skipped;
    }
}