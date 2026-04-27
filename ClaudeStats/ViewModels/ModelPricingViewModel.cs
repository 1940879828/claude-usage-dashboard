using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ClaudeStats.Models;
using ClaudeStats.Services;

namespace ClaudeStats.ViewModels;

// ── Row wrappers ─────────────────────────────────────────────────────────────

public partial class AppBillingDefaultRow : ObservableObject
{
    public string App { get; }

    [ObservableProperty] private double _defaultMultiplier;
    [ObservableProperty] private string _billingMode = string.Empty;

    public AppBillingDefaultRow(AppBillingDefault src)
    {
        App               = src.App;
        _defaultMultiplier = src.DefaultMultiplier;
        _billingMode      = src.BillingMode;
    }

    public AppBillingDefault ToModel() => new()
    {
        App               = App,
        DefaultMultiplier = DefaultMultiplier,
        BillingMode       = BillingMode
    };
}

public partial class ModelPricingRow : ObservableObject
{
    [ObservableProperty] private string _modelId          = string.Empty;
    [ObservableProperty] private string _displayName      = string.Empty;
    [ObservableProperty] private double _inputPer1M;
    [ObservableProperty] private double _outputPer1M;
    [ObservableProperty] private double _cacheHitPer1M;
    [ObservableProperty] private double _cacheCreationPer1M;

    public ModelPricingRow() { }

    public ModelPricingRow(ModelPricing src)
    {
        _modelId           = src.ModelId;
        _displayName       = src.DisplayName;
        _inputPer1M        = src.InputPer1M;
        _outputPer1M       = src.OutputPer1M;
        _cacheHitPer1M     = src.CacheHitPer1M;
        _cacheCreationPer1M = src.CacheCreationPer1M;
    }

    public ModelPricing ToModel() => new()
    {
        ModelId            = ModelId,
        DisplayName        = DisplayName,
        InputPer1M         = InputPer1M,
        OutputPer1M        = OutputPer1M,
        CacheHitPer1M      = CacheHitPer1M,
        CacheCreationPer1M = CacheCreationPer1M
    };
}

// ── ViewModel ────────────────────────────────────────────────────────────────

public partial class ModelPricingViewModel : ObservableObject
{
    private readonly PricingService _svc;
    private ModelPricingRow?        _editingRow;

    public static readonly IReadOnlyList<string> BillingModes =
        ["返回模型"];

    [ObservableProperty] private ObservableCollection<AppBillingDefaultRow> _billingDefaults = [];
    [ObservableProperty] private ObservableCollection<ModelPricingRow>      _modelPricings   = [];

    [ObservableProperty] private bool   _isEditPanelOpen;
    [ObservableProperty] private bool   _isEditing;
    [ObservableProperty] private string _editModelId          = string.Empty;
    [ObservableProperty] private string _editDisplayName      = string.Empty;
    [ObservableProperty] private string _editInputCost        = string.Empty;
    [ObservableProperty] private string _editOutputCost       = string.Empty;
    [ObservableProperty] private string _editCacheHitCost     = string.Empty;
    [ObservableProperty] private string _editCacheCreationCost = string.Empty;
    [ObservableProperty] private string _editError            = string.Empty;

    public string EditPanelTitle => IsEditing ? "编辑模型" : "添加模型";

    partial void OnIsEditingChanged(bool value) =>
        OnPropertyChanged(nameof(EditPanelTitle));

    public ModelPricingViewModel(PricingService svc) => _svc = svc;

    public async Task LoadAsync()
    {
        var cfg = await _svc.LoadAsync();
        BillingDefaults = new ObservableCollection<AppBillingDefaultRow>(
            cfg.AppBillingDefaults.Select(r => new AppBillingDefaultRow(r)));
        ModelPricings = new ObservableCollection<ModelPricingRow>(
            cfg.ModelPricings.Select(r => new ModelPricingRow(r)));
    }

    // ── Save billing defaults ────────────────────────────────────────────────

    [RelayCommand]
    private async Task SaveBillingDefaultsAsync()
    {
        await _svc.SaveAsync(BuildConfig());
    }

    // ── Add ─────────────────────────────────────────────────────────────────

    [RelayCommand]
    private void BeginAdd()
    {
        _editingRow           = null;
        EditModelId           = string.Empty;
        EditDisplayName       = string.Empty;
        EditInputCost         = string.Empty;
        EditOutputCost        = string.Empty;
        EditCacheHitCost      = string.Empty;
        EditCacheCreationCost = string.Empty;
        EditError             = string.Empty;
        IsEditing             = false;
        IsEditPanelOpen       = true;
    }

    // ── Edit ─────────────────────────────────────────────────────────────────

    [RelayCommand]
    private void BeginEdit(ModelPricingRow row)
    {
        _editingRow           = row;
        EditModelId           = row.ModelId;
        EditDisplayName       = row.DisplayName;
        EditInputCost         = row.InputPer1M.ToString("G");
        EditOutputCost        = row.OutputPer1M.ToString("G");
        EditCacheHitCost      = row.CacheHitPer1M.ToString("G");
        EditCacheCreationCost = row.CacheCreationPer1M.ToString("G");
        EditError             = string.Empty;
        IsEditing             = true;
        IsEditPanelOpen       = true;
    }

    // ── Commit ───────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task CommitEditAsync()
    {
        // Validate
        if (string.IsNullOrWhiteSpace(EditModelId))
        {
            EditError = "模型 ID 不能为空";
            return;
        }
        if (!double.TryParse(EditInputCost,        out double input)  || input < 0 ||
            !double.TryParse(EditOutputCost,       out double output) || output < 0 ||
            !double.TryParse(EditCacheHitCost,     out double cacheHit) || cacheHit < 0 ||
            !double.TryParse(EditCacheCreationCost, out double cacheCreate) || cacheCreate < 0)
        {
            EditError = "成本字段必须是非负数字";
            return;
        }

        // Duplicate check
        bool isDuplicate = ModelPricings.Any(r =>
            r != _editingRow &&
            string.Equals(r.ModelId, EditModelId.Trim(), StringComparison.OrdinalIgnoreCase));
        if (isDuplicate)
        {
            EditError = "模型 ID 已存在";
            return;
        }

        if (IsEditing && _editingRow != null)
        {
            _editingRow.ModelId           = EditModelId.Trim();
            _editingRow.DisplayName       = EditDisplayName.Trim();
            _editingRow.InputPer1M        = input;
            _editingRow.OutputPer1M       = output;
            _editingRow.CacheHitPer1M     = cacheHit;
            _editingRow.CacheCreationPer1M = cacheCreate;
        }
        else
        {
            ModelPricings.Add(new ModelPricingRow
            {
                ModelId            = EditModelId.Trim(),
                DisplayName        = EditDisplayName.Trim(),
                InputPer1M         = input,
                OutputPer1M        = output,
                CacheHitPer1M      = cacheHit,
                CacheCreationPer1M = cacheCreate
            });
        }

        await _svc.SaveAsync(BuildConfig());
        IsEditPanelOpen = false;
        EditError       = string.Empty;
    }

    // ── Cancel ───────────────────────────────────────────────────────────────

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditPanelOpen = false;
        EditError       = string.Empty;
    }

    // ── Delete ───────────────────────────────────────────────────────────────

    [RelayCommand]
    private async Task DeleteModelAsync(ModelPricingRow row)
    {
        ModelPricings.Remove(row);
        await _svc.SaveAsync(BuildConfig());
    }

    // ── Helper ───────────────────────────────────────────────────────────────

    private PricingConfig BuildConfig() => new()
    {
        AppBillingDefaults = BillingDefaults.Select(r => r.ToModel()).ToList(),
        ModelPricings      = ModelPricings.Select(r => r.ToModel()).ToList()
    };
}
