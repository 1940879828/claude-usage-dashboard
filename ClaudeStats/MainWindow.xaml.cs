using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using ClaudeStats.Models;
using ClaudeStats.ViewModels;

namespace ClaudeStats;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    // Tab pages & buttons, kept in sync arrays for easy index-based switching
    private FrameworkElement[] _pages      = null!;
    private ToggleButton[]     _tabs       = null!;
    private ToggleButton[]     _timeRanges = null!;

    public MainWindow()
    {
        InitializeComponent();
        _vm = new MainViewModel();
        DataContext = _vm;
    }

    // ── Loaded ────────────────────────────────────────────────
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        _pages      = [PageDashboard, PageLogs, PageProviders, PageModels, PagePricing];
        _tabs       = [Tab0, Tab1, Tab2, Tab3, Tab4];
        _timeRanges = [TR0, TR2, TR3, TR4];

        // Data-source status
        DataStatusLabel.Text = _vm.DataStatus;

        // Pin icon initial state
        UpdatePinIcon();

        // Enable native edge resize via WM_NCHITTEST hook
        var hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);

        // Subscribe to VM status changes
        _vm.PropertyChanged += (_, args) =>
        {
            switch (args.PropertyName)
            {
                case nameof(MainViewModel.StatusText):
                    StatusLabel.Text = _vm.StatusText;
                    break;
                case nameof(MainViewModel.IsLoading):
                    SetSpinner(_vm.IsLoading);
                    break;
                case nameof(MainViewModel.IsTopmost):
                    UpdatePinIcon();
                    break;
            }
        };

        // Initial load (already triggered by VM constructor, but bind pages first)
        PageDashboard.DataContext   = _vm.Dashboard;
        PageLogs.DataContext        = _vm.RequestLogs;
        PageProviders.DataContext   = _vm.ProviderStats;
        PageModels.DataContext      = _vm.ModelStats;
        PagePricing.DataContext     = _vm.ModelPricing;

    }

    // ── Tab switching ─────────────────────────────────────────
    private void TabButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton btn || btn.Tag is not string tagStr) return;
        if (!int.TryParse(tagStr, out int idx)) return;

        for (int i = 0; i < _tabs.Length; i++)
        {
            _tabs[i].IsChecked = (i == idx);
            _pages[i].Visibility = (i == idx) ? Visibility.Visible : Visibility.Collapsed;
        }

        _vm.TabIndex = idx;
        // Refresh is triggered by TabIndex change in VM
    }

    // ── Time-range selection ──────────────────────────────────
    private int _lastTimeRangeIdx = 0;

    private void TimeRange_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not ToggleButton btn || btn.Tag is not string tagStr) return;
        if (!int.TryParse(tagStr, out int idx)) return;

        for (int i = 0; i < _timeRanges.Length; i++)
            _timeRanges[i].IsChecked = (i == idx);

        if (idx == 3) // Custom — open picker
        {
            StartDatePicker.SelectedDate ??= DateTime.Today.AddDays(-6);
            EndDatePicker.SelectedDate   ??= DateTime.Today;
            DateRangePopup.IsOpen = true;
            return;
        }

        _lastTimeRangeIdx = idx;
        _vm.SelectPreset(idx);   // stores index so each refresh re-evaluates the range
    }

    private void ApplyDateRange_Click(object sender, RoutedEventArgs e)
    {
        DateRangePopup.IsOpen = false;
        if (StartDatePicker.SelectedDate is not DateTime start ||
            EndDatePicker.SelectedDate   is not DateTime end) return;
        if (start > end) (start, end) = (end, start);
        _vm.SelectPreset(-1);                          // mark as custom (no factory re-eval)
        _vm.SelectedRange = TimeRange.Custom(start, end);
    }

    private void CancelDateRange_Click(object sender, RoutedEventArgs e)
    {
        DateRangePopup.IsOpen = false;
        // Restore previously active pill
        for (int i = 0; i < _timeRanges.Length; i++)
            _timeRanges[i].IsChecked = (i == _lastTimeRangeIdx);
    }

    // ── Title bar drag ────────────────────────────────────────
    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal : WindowState.Maximized;
            return;
        }
        DragMove();
    }

    // ── Buttons ───────────────────────────────────────────────
    private void RefreshBtn_Click(object sender, RoutedEventArgs e)
        => _ = _vm.RefreshAsync();

    private void PinBtn_Click(object sender, RoutedEventArgs e)
    {
        _vm.ToggleTopmostCommand.Execute(null);
        UpdatePinIcon();
    }

    private void MinimizeBtn_Click(object sender, RoutedEventArgs e)
        => Hide();

    private void CloseBtn_Click(object sender, RoutedEventArgs e)
        => Hide();

    // ── Resize grip ───────────────────────────────────────────
    private void ResizeGrip_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
            SendMessage(new WindowInteropHelper(this).Handle, 0x0112, (IntPtr)0xF008, IntPtr.Zero);
    }

    // ── Win32 edge-resize ─────────────────────────────────────
    private const int WM_NCHITTEST = 0x0084;
    private const int HTLEFT = 10, HTRIGHT = 11, HTTOP = 12,
                      HTTOPLEFT = 13, HTTOPRIGHT = 14,
                      HTBOTTOM = 15, HTBOTTOMLEFT = 16, HTBOTTOMRIGHT = 17;

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_NCHITTEST)
        {
            int x = unchecked((short)(lParam.ToInt32() & 0xFFFF));
            int y = unchecked((short)((lParam.ToInt32() >> 16) & 0xFFFF));
            var pt  = PointFromScreen(new Point(x, y));
            const double b = 8;

            bool left   = pt.X < b;
            bool right  = pt.X > ActualWidth  - b;
            bool top    = pt.Y < b;
            bool bottom = pt.Y > ActualHeight - b;

            if (top    && left)  { handled = true; return (IntPtr)HTTOPLEFT;     }
            if (top    && right) { handled = true; return (IntPtr)HTTOPRIGHT;    }
            if (bottom && left)  { handled = true; return (IntPtr)HTBOTTOMLEFT;  }
            if (bottom && right) { handled = true; return (IntPtr)HTBOTTOMRIGHT; }
            if (left)            { handled = true; return (IntPtr)HTLEFT;        }
            if (right)           { handled = true; return (IntPtr)HTRIGHT;       }
            if (top)             { handled = true; return (IntPtr)HTTOP;         }
            if (bottom)          { handled = true; return (IntPtr)HTBOTTOM;      }
        }
        return IntPtr.Zero;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

    // ── Helpers ───────────────────────────────────────────────
    private void UpdatePinIcon() =>
        PinIcon.Opacity = _vm.IsTopmost ? 1.0 : 0.35;

    private void SetSpinner(bool on)
    {
        Spinner.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        if (on)
        {
            var anim = new DoubleAnimation(0, 360, new Duration(TimeSpan.FromSeconds(1)))
            { RepeatBehavior = RepeatBehavior.Forever };
            SpinAngle.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, anim);
        }
        else
        {
            SpinAngle.BeginAnimation(System.Windows.Media.RotateTransform.AngleProperty, null);
        }
    }
}
