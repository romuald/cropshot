using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using CropShot.Services;

namespace CropShot;

public partial class OverlayWindow : Window
{
    private bool _dragging;
    private Point _start;
    private Bitmap? _screen;

    public event Action<string>? Saved;
    public event Action<string>? CaptureFailed;

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RectStruct rect);

    private struct RectStruct
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public OverlayWindow()
    {
        InitializeComponent();

        Rect bounds = ScreenService.GetVirtualScreenBounds();
        Left = bounds.Left;
        Top = bounds.Top;
        Width = bounds.Width;
        Height = bounds.Height;

        _screen = ScreenService.CaptureVirtualScreen();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Hint.Text = "Drag to select a region — Esc to cancel";
        SizeBadge.Visibility = Visibility.Collapsed;
        Activate();
        Keyboard.Focus(this);
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        _dragging = true;
        _start = e.GetPosition(this);
        SelectionRect.Visibility = Visibility.Visible;
        SizeBadge.Visibility = Visibility.Visible;
        Surface.CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging)
        {
            return;
        }

        Point pos = e.GetPosition(this);
        Rect rect = BuildRect(_start, pos);

        Canvas.SetLeft(SelectionRect, rect.Left);
        Canvas.SetTop(SelectionRect, rect.Top);
        SelectionRect.Width = rect.Width;
        SelectionRect.Height = rect.Height;

        (int px, int py, int pw, int ph) = ToPhysicalPixels(rect);
        SizeText.Text = $"{pw} × {ph} px";

        double badgeLeft = Math.Min(pos.X + 12, ActualWidth - SizeBadge.ActualWidth - 12);
        double badgeTop = Math.Min(pos.Y + 12, ActualHeight - SizeBadge.ActualHeight - 12);
        Canvas.SetLeft(SizeBadge, badgeLeft);
        Canvas.SetTop(SizeBadge, badgeTop);

        e.Handled = true;
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        _dragging = false;
        Surface.ReleaseMouseCapture();

        Rect rect = BuildRect(_start, e.GetPosition(this));
        if (rect.Width < 2 || rect.Height < 2)
        {
            Close();
            return;
        }

        try
        {
            (int x, int y, int width, int height) = ToPhysicalPixels(rect);
            if (_screen == null)
            {
                throw new InvalidOperationException("Screen capture is unavailable.");
            }
            string path = ScreenService.SaveCrop(
                _screen, x, y, width, height, SettingsService.Current.SaveFolder);
            Saved?.Invoke(path);
        }
        catch (Exception ex)
        {
            CaptureFailed?.Invoke(ex.Message);
        }
        finally
        {
            Close();
        }
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }

    private static Rect BuildRect(Point a, Point b)
    {
        return new Rect(
            Math.Min(a.X, b.X),
            Math.Min(a.Y, b.Y),
            Math.Abs(a.X - b.X),
            Math.Abs(a.Y - b.Y));
    }

    private (int X, int Y, int Width, int Height) ToPhysicalPixels(Rect dipRect)
    {
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        GetWindowRect(hwnd, out RectStruct window);

        double scaleX = (window.Right - window.Left) / ActualWidth;
        double scaleY = (window.Bottom - window.Top) / ActualHeight;

        int x = (int)Math.Round(window.Left + (dipRect.Left - Left) * scaleX);
        int y = (int)Math.Round(window.Top + (dipRect.Top - Top) * scaleY);
        int width = (int)Math.Round(dipRect.Width * scaleX);
        int height = (int)Math.Round(dipRect.Height * scaleY);

        return (x, y, Math.Max(1, width), Math.Max(1, height));
    }

    protected override void OnClosed(EventArgs e)
    {
        _screen?.Dispose();
        _screen = null;
        base.OnClosed(e);
    }
}
