using System.Windows;
using System.Windows.Forms;
using Microsoft.Win32;
using DrawingColor = System.Drawing.Color;
using DrawingBrush = System.Drawing.SolidBrush;
using DrawingFont  = System.Drawing.Font;
using DrawingIcon  = System.Drawing.Icon;
using DrawingBitmap = System.Drawing.Bitmap;
using DrawingGraphics = System.Drawing.Graphics;
using Application  = System.Windows.Application;
using MessageBox   = System.Windows.MessageBox;

namespace ClaudeStats;

public partial class App : Application
{
    private NotifyIcon?  _tray;
    private MainWindow?  _mainWindow;
    private static Mutex? _mutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        // ── Global crash logger ───────────────────────────
        var logPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            "ClaudeStats_crash.log");

        AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
            File.AppendAllText(logPath, $"[{DateTime.Now}] CRASH: {ex.ExceptionObject}\n\n");

        DispatcherUnhandledException += (_, ex) =>
        {
            File.AppendAllText(logPath, $"[{DateTime.Now}] UI CRASH: {ex.Exception}\n\n");
            MessageBox.Show($"启动错误：\n{ex.Exception.Message}\n\n详情已写入桌面 ClaudeStats_crash.log",
                "Claude Stats 错误", MessageBoxButton.OK, MessageBoxImage.Error);
            ex.Handled = true;
        };

        // ── Single-instance guard ──────────────────────────
        _mutex = new Mutex(true, "ClaudeStats_SingleInstance_v1", out bool isNew);
        if (!isNew)
        {
            MessageBox.Show("Claude Stats 已在运行中。\n请检查系统托盘。",
                "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        base.OnStartup(e);

        // ── System Tray icon ──────────────────────────────
        _tray = new NotifyIcon
        {
            Icon             = BuildIcon(),
            Text             = "Claude Stats",
            Visible          = true,
            ContextMenuStrip = BuildContextMenu()
        };
        _tray.DoubleClick        += (_, _) => ShowWindow();
        _tray.BalloonTipTitle     = "Claude Stats";
        _tray.BalloonTipText      = "Claude Stats 正在后台运行，双击图标打开。";
        _tray.ShowBalloonTip(2000);

        // ── Main window ───────────────────────────────────
        _mainWindow = new MainWindow();
        _mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _mutex?.ReleaseMutex();
        base.OnExit(e);
    }

    public void ShowWindow()
    {
        if (_mainWindow is null) return;
        _mainWindow.Show();
        _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
    }

    public void ExitApp() => Shutdown();

    // ── Startup registry ──────────────────────────────────────
    private const string RunKey  = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "ClaudeStats";

    private static bool IsStartupEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(AppName) is not null;
    }

    private static void SetStartup(bool enable)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (key is null) return;
        if (enable)
            key.SetValue(AppName, Environment.ProcessPath ?? "");
        else
            key.DeleteValue(AppName, throwOnMissingValue: false);
    }

    private ContextMenuStrip BuildContextMenu()
    {
        var menu    = new ContextMenuStrip();
        var show    = new ToolStripMenuItem("显示");
        var startup = new ToolStripMenuItem("开机自启")
        {
            CheckOnClick = true,
            Checked      = IsStartupEnabled()
        };
        var exit = new ToolStripMenuItem("退出");

        show.Click    += (_, _) => ShowWindow();
        startup.Click += (_, _) => SetStartup(startup.Checked);
        exit.Click    += (_, _) => ExitApp();

        menu.Items.Add(show);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(startup);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exit);
        return menu;
    }

    private static DrawingIcon BuildIcon()
    {
        using var bmp = new DrawingBitmap(32, 32);
        using var g   = DrawingGraphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(DrawingColor.Transparent);

        using var bgBrush   = new DrawingBrush(DrawingColor.FromArgb(220, 13, 17, 23));
        using var fillBrush = new DrawingBrush(DrawingColor.FromArgb(88, 166, 255));
        using var txtBrush  = new DrawingBrush(DrawingColor.White);
        using var font      = new DrawingFont("Segoe UI", 15f, System.Drawing.FontStyle.Bold,
                                              System.Drawing.GraphicsUnit.Pixel);

        g.FillEllipse(bgBrush,   1,  1, 30, 30);
        g.FillEllipse(fillBrush, 6,  6, 20, 20);
        g.DrawString("C", font, txtBrush, 9f, 7f);

        return DrawingIcon.FromHandle(bmp.GetHicon());
    }
}
