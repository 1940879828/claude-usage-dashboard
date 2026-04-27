using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClaudeStats.Models;
using ClaudeStats.Services;

namespace ClaudeStats.ViewModels;

public partial class RequestLogsViewModel : ObservableObject
{
    private readonly DataService _svc;
    private TimeRange?           _range;
    private int                  _page;
    private const int            PageSize = 100;

    [ObservableProperty] private ObservableCollection<UsageRecord> _records = [];
    [ObservableProperty] private bool   _hasMore;
    [ObservableProperty] private string _countLabel = "";

    public RequestLogsViewModel(DataService svc) => _svc = svc;

    public async Task LoadAsync(TimeRange range)
    {
        _range = range;
        _page  = 0;
        var rows = await _svc.GetLogsAsync(range, 0, PageSize);
        Records    = new ObservableCollection<UsageRecord>(rows);
        HasMore    = rows.Count == PageSize;
        CountLabel = HasMore ? $"{Records.Count}+ 条" : $"{Records.Count} 条";
    }

    [RelayCommand]
    private async Task LoadMoreAsync()
    {
        if (_range is null || !HasMore) return;
        _page++;
        var rows = await _svc.GetLogsAsync(_range, _page, PageSize);
        foreach (var r in rows) Records.Add(r);
        HasMore    = rows.Count == PageSize;
        CountLabel = HasMore ? $"{Records.Count}+ 条" : $"{Records.Count} 条";
    }
}
