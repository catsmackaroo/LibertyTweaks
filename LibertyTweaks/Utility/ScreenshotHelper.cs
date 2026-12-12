using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.IO;
using System;

public static class ScreenshotHelper
{
    public static void TakeScreenshot(string filePath = null)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var screenshotsDir = Path.Combine(baseDir, "Screenshots");
            Directory.CreateDirectory(screenshotsDir);

            var name = $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            filePath = Path.Combine(screenshotsDir, name);
        }

        Rectangle bounds = Screen.PrimaryScreen.Bounds;

        using (Bitmap bitmap = new Bitmap(bounds.Width, bounds.Height))
        {
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
            }
            bitmap.Save(filePath, ImageFormat.Png);
        }
    }

}
