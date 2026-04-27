using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ClaudeStats.Models;
using ClaudeStats.Services;

namespace ClaudeStats.ViewModels;

public partial class ModelStatsViewModel : ObservableObject
{
    private readonly DataService _svc;

    [ObservableProperty] private ObservableCollection<ModelStats> _stats = [];

    public ModelStatsViewModel(DataService svc) => _svc = svc;

    public async Task LoadAsync(TimeRange range)
    {
        var rows = await _svc.GetModelStatsAsync(range);
        Stats = new ObservableCollection<ModelStats>(rows);
    }
}
