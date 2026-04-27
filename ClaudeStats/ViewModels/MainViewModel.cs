using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClaudeStats.Models;
using ClaudeStats.Services;

namespace ClaudeStats.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly DataService      _svc;
    private readonly DispatcherTimer  _timer;

    // ── Window state ─────────────────────────────────────────
    [ObservableProperty] private bool   _isTopmost   = true;
    [ObservableProperty] private bool   _isLoading   = false;
    [ObservableProperty] private string _statusText  = "就绪";
    [ObservableProperty] private int    _tabIndex    = 0;
    [ObservableProperty] private string _dataStatus  = "";

    // ── Time range ───────────────────────────────────────────
    public List<TimeRange> TimeRanges { get; } =
    [
        TimeRange.Today(),
        TimeRange.Last7Days(),
        TimeRange.Last30Days(),
        // index 3 is Custom — created on demand in MainWindow
    ];

    [ObservableProperty]
    private TimeRange _selectedRange;

    // ── Child VMs ────────────────────────────────────────────
    public DashboardViewModel     Dashboard     { get; }
    public RequestLogsViewModel   RequestLogs   { get; }
    public ProviderStatsViewModel  ProviderStats { get; }
    public ModelStatsViewModel    ModelStats    { get; }
    public ModelPricingViewModel  ModelPricing  { get; }

    public MainViewModel()
    {
        _svc          = new DataService();
        _selectedRange = TimeRanges[0];
        DataStatus    = _svc.StatusInfo;

        Dashboard     = new DashboardViewModel(_svc);
        RequestLogs   = new RequestLogsViewModel(_svc);
        ProviderStats = new ProviderStatsViewModel(_svc);
        ModelStats    = new ModelStatsViewModel(_svc);
        ModelPricing  = new ModelPricingViewModel(new PricingService());

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += async (_, _) => await RefreshAsync();
        _timer.Start();

        _ = RefreshAsync();
        _ = ModelPricing.LoadAsync();
    }

    partial void OnSelectedRangeChanged(TimeRange value) => _ = RefreshAsync();
    partial void OnTabIndexChanged(int value)            => _ = RefreshAsync();

    [RelayCommand]
    public async Task RefreshAsync()
    {
        IsLoading  = true;
        StatusText = "加载中…";
        try
        {
            switch (TabIndex)
            {
                case 0: await Dashboard.LoadAsync(SelectedRange);     break;
                case 1: await RequestLogs.LoadAsync(SelectedRange);   break;
                case 2: await ProviderStats.LoadAsync(SelectedRange); break;
                case 3: await ModelStats.LoadAsync(SelectedRange);    break;
                case 4: /* pricing config — no time-range data */     break;
            }
            StatusText = $"已更新  {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            StatusText = $"错误: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ToggleTopmost() => IsTopmost = !IsTopmost;
}
