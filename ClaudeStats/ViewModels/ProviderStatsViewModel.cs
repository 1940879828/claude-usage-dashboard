using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ClaudeStats.Models;
using ClaudeStats.Services;

namespace ClaudeStats.ViewModels;

public partial class ProviderStatsViewModel : ObservableObject
{
    private readonly DataService _svc;

    [ObservableProperty] private ObservableCollection<ProviderStats> _stats = [];

    public ProviderStatsViewModel(DataService svc) => _svc = svc;

    public async Task LoadAsync(TimeRange range)
    {
        var rows = await _svc.GetProviderStatsAsync(range);
        Stats = new ObservableCollection<ProviderStats>(rows);
    }
}
