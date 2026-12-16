using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using CropShot.Services;
using WinForms = System.Windows.Forms;

namespace CropShot;

public partial class App : Application
{
    private const int HotkeyId = 9001;
    private const int WmHotkey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint VkC = 0x43;

    private Mutex? _mutex;
    private WinForms.NotifyIcon? _trayIcon;
    private Window? _helperWindow;
    private HwndSource? _source;
    private OverlayWindow? _overlay;
    private SettingsWindow? _settingsWindow;

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, @"Global\CropShot_SingleInstance", out bool isNew);
        if (!isNew)
        {
            Shutdown();
            return;
        }

        SettingsService.Load();
        Directory.CreateDirectory(SettingsService.Current.SaveFolder);

        CreateTrayIcon();
        RegisterGlobalHotkey();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        UnregisterGlobalHotkey();
        if (_trayIcon != null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }

    private void CreateTrayIcon()
    {
        _trayIcon = new WinForms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Application,
            Text = "CropShot — press Ctrl+Alt+C to capture",
            Visible = true
        };

        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add("Capture now (Ctrl+Alt+C)", null, (_, _) => StartCapture());
        menu.Items.Add("Settings…", null, (_, _) => ShowSettings());
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Shutdown());
        _trayIcon.ContextMenuStrip = menu;
    }

    private void RegisterGlobalHotkey()
    {
        _helperWindow = new Window
        {
            Width = 0,
            Height = 0,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Title = "CropShot"
        };
        _helperWindow.Show();
        _helperWindow.Hide();

        IntPtr hwnd = new WindowInteropHelper(_helperWindow).Handle;
        _source = HwndSource.FromHwnd(hwnd);
        _source?.AddHook(WndProc);
        RegisterHotKey(hwnd, HotkeyId, ModControl | ModAlt, VkC);
    }

    private void UnregisterGlobalHotkey()
    {
        if (_helperWindow == null)
        {
            return;
        }
        IntPtr hwnd = new WindowInteropHelper(_helperWindow).Handle;
        if (hwnd != IntPtr.Zero)
        {
            UnregisterHotKey(hwnd, HotkeyId);
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            Dispatcher.BeginInvoke(StartCapture);
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void StartCapture()
    {
        if (_overlay != null)
        {
            return;
        }

        try
        {
            _overlay = new OverlayWindow();
            _overlay.Saved += path =>
            {
                _trayIcon?.ShowBalloonTip(2500, "Screenshot saved", path, WinForms.ToolTipIcon.Info);
            };
            _overlay.CaptureFailed += message =>
            {
                _trayIcon?.ShowBalloonTip(3000, "CropShot", $"Capture failed: {message}", WinForms.ToolTipIcon.Error);
            };
            _overlay.Closed += (_, _) => _overlay = null;
            _overlay.Show();
            _overlay.Activate();
        }
        catch (Exception ex)
        {
            _trayIcon?.ShowBalloonTip(3000, "CropShot", $"Capture failed: {ex.Message}", WinForms.ToolTipIcon.Error);
            _overlay = null;
        }
    }

    private void ShowSettings()
    {
        if (_settingsWindow != null)
        {
            _settingsWindow.Activate();
            return;
        }

        _settingsWindow = new SettingsWindow();
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
    }
}
