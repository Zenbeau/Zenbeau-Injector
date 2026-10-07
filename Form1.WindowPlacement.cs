using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Globalization;
using System.Windows.Forms;

namespace Zenbeau_Injector
{
    public partial class Form1
    {
        private string windowPlacementPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "window-placement.txt");
        private FormWindowState lastNonMinimizedState = FormWindowState.Normal;

        private void RestoreWindowPlacement()
        {
            // Create the hidden window on the system-DPI monitor first. Framework
            // 4.8 can retain that DPI when its first handle is created on another
            // monitor; moving an existing handle delivers the proper DPI change.
            Rectangle primaryArea = Screen.PrimaryScreen.WorkingArea;
            StartPosition = FormStartPosition.Manual;
            Location = new Point(primaryArea.Left + Math.Max(0, (primaryArea.Width - Width) / 2),
                primaryArea.Top + Math.Max(0, (primaryArea.Height - Height) / 2));
            if (!IsHandleCreated) CreateHandle();
            try
            {
                if (!File.Exists(windowPlacementPath))
                    return;
                string[] values = File.ReadAllLines(windowPlacementPath);
                int x, y, width, height;
                bool maximized;
                if ((values.Length != 5 && values.Length != 6) || !int.TryParse(values[0], out x) || !int.TryParse(values[1], out y)
                    || !int.TryParse(values[2], out width) || !int.TryParse(values[3], out height)
                    || !bool.TryParse(values[4], out maximized) || width <= 0 || height <= 0)
                    return;
                float savedZoom;
                if (values.Length == 6 && float.TryParse(values[5], NumberStyles.Float, CultureInfo.InvariantCulture, out savedZoom)
                    && !float.IsNaN(savedZoom) && !float.IsInfinity(savedZoom))
                    SetUiZoom(savedZoom);

                Rectangle savedBounds = new Rectangle(x, y, width, height);
                Rectangle workArea = Screen.FromRectangle(savedBounds).WorkingArea;
                // Recover onto an available monitor if its former monitor was disconnected.
                width = Math.Max(MinimumSize.Width, Math.Min(width, workArea.Width));
                height = Math.Max(MinimumSize.Height, Math.Min(height, workArea.Height));
                x = Math.Max(workArea.Left, Math.Min(x, workArea.Right - width));
                y = Math.Max(workArea.Top, Math.Min(y, workArea.Bottom - height));
                StartPosition = FormStartPosition.Manual;
                // Deliver the monitor change before restoring the saved pixel size.
                Location = new Point(x, y);
                Bounds = new Rectangle(x, y, width, height);
                if (maximized && MaximizeBox)
                    WindowState = FormWindowState.Maximized;
                lastNonMinimizedState = WindowState;
            }
            catch (IOException error)
            {
                Debug.WriteLine("Unable to restore window placement: " + error.Message);
            }
            catch (UnauthorizedAccessException error)
            {
                Debug.WriteLine("Unable to restore window placement: " + error.Message);
            }
        }

        private void SaveWindowPlacement()
        {
            Rectangle bounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;
            try
            {
                File.WriteAllLines(windowPlacementPath, new[]
                {
                    bounds.X.ToString(), bounds.Y.ToString(), bounds.Width.ToString(), bounds.Height.ToString(),
                    (MaximizeBox && lastNonMinimizedState == FormWindowState.Maximized).ToString(),
                    uiZoom.ToString(CultureInfo.InvariantCulture)
                });
            }
            catch (IOException error)
            {
                Debug.WriteLine("Unable to save window placement: " + error.Message);
            }
            catch (UnauthorizedAccessException error)
            {
                Debug.WriteLine("Unable to save window placement: " + error.Message);
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState != FormWindowState.Minimized)
                lastNonMinimizedState = WindowState;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (!e.Cancel)
                SaveWindowPlacement();
        }
    }
}
