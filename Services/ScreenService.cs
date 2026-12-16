using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace CropShot.Services;

public static class ScreenService
{
    private const int SmXVirtualScreen = 76;
    private const int SmYVirtualScreen = 77;
    private const int SmCxVirtualScreen = 78;
    private const int SmCyVirtualScreen = 79;

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);

    public static Rect GetVirtualScreenBounds()
    {
        return new Rect(
            GetSystemMetrics(SmXVirtualScreen),
            GetSystemMetrics(SmYVirtualScreen),
            GetSystemMetrics(SmCxVirtualScreen),
            GetSystemMetrics(SmCyVirtualScreen));
    }

    public static Bitmap CaptureVirtualScreen()
    {
        Rect bounds = GetVirtualScreenBounds();
        var bitmap = new Bitmap((int)bounds.Width, (int)bounds.Height, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen((int)bounds.X, (int)bounds.Y, 0, 0, new Size((int)bounds.Width, (int)bounds.Height));
        }
        return bitmap;
    }

    public static string SaveCrop(Bitmap screen, int x, int y, int width, int height, string folder)
    {
        x = Math.Clamp(x, 0, screen.Width - 1);
        y = Math.Clamp(y, 0, screen.Height - 1);
        width = Math.Clamp(width, 1, screen.Width - x);
        height = Math.Clamp(height, 1, screen.Height - y);

        Directory.CreateDirectory(folder);

        string path = Path.Combine(folder, $"CropShot_{DateTime.Now:yyyyMMdd_HHmmss}.png");
        for (int attempt = 1; File.Exists(path); attempt++)
        {
            path = Path.Combine(folder, $"CropShot_{DateTime.Now:yyyyMMdd_HHmmss}_{attempt}.png");
        }

        using Bitmap crop = screen.Clone(new Rectangle(x, y, width, height), screen.PixelFormat);
        crop.Save(path, ImageFormat.Png);
        return path;
    }
}
