using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Zenbeau_Injector
{
    public partial class Form1
    {
        private Dictionary<string, IntPtr> foregroundProcessWindows = new Dictionary<string, IntPtr>();
        private readonly Dictionary<string, Icon> foregroundProcessIcons = new Dictionary<string, Icon>();
        private readonly Icon defaultProcessIcon = (Icon)SystemIcons.Application.Clone();
        private int processIconGeneration, processRowHeight, processIconSize, processRowPadding;
        private PictureBox selectedProcessPicture;
        private Icon selectedProcessIcon;
        private string selectedProcessIconEntry;
        private int selectedProcessIconGeneration;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder path, ref uint length);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHDefExtractIcon(string path, int index, uint flags, out IntPtr large, out IntPtr small, uint size);
        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr icon);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam, IntPtr lParam,
            uint flags, uint timeout, out IntPtr result);

        private void InitializeProcessIcons()
        {
            cmbProcesses.IntegralHeight = false;
            cmbProcesses.MeasureItem += (sender, args) => args.ItemHeight = ProcessItemHeight(args.Index);
            cmbProcesses.DrawItem += DrawProcessItem;
            cmbProcesses.DrawMode = DrawMode.OwnerDrawVariable;
            Disposed += (sender, args) =>
            {
                processIconGeneration++;
                selectedProcessIconGeneration++;
                selectedProcessIcon?.Dispose();
                foreach (Icon icon in foregroundProcessIcons.Values) icon?.Dispose();
                foregroundProcessIcons.Clear();
                defaultProcessIcon.Dispose();
            };
        }

        private void UpdateSelectedProcessIcon(string entry)
        {
            if (IsDisposed || Disposing || selectedProcessPicture == null || entry == selectedProcessIconEntry) return;
            int generation = ++selectedProcessIconGeneration;
            selectedProcessIconEntry = entry;
            selectedProcessIcon?.Dispose();
            selectedProcessIcon = null;
            selectedProcessPicture.Visible = entry != null;
            selectedProcessPicture.Invalidate();
            RequestResponsiveLayout();
            if (entry == null) return;

            Icon cached;
            if (foregroundProcessIcons.TryGetValue(entry, out cached) && cached != null)
            {
                selectedProcessIcon = (Icon)cached.Clone();
                return;
            }
            IntPtr window;
            foregroundProcessWindows.TryGetValue(entry, out window);
            int dpi = WindowDpi;
            Task.Run(() =>
            {
                Icon loaded = LoadProcessIcon(entry, window, dpi);
                try
                {
                    if (IsDisposed || Disposing || !IsHandleCreated) { loaded?.Dispose(); return; }
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed || Disposing || generation != selectedProcessIconGeneration)
                        { loaded?.Dispose(); return; }
                        selectedProcessIcon = loaded;
                        selectedProcessPicture.Invalidate();
                    }));
                }
                catch (InvalidOperationException) { loaded?.Dispose(); }
            });
        }

        private int ProcessItemHeight(int index)
        {
            bool foreground = index >= 0 && index < cmbProcesses.Items.Count
                && foregroundProcessWindows.ContainsKey(cmbProcesses.Items[index].ToString());
            return Math.Max(cmbProcesses.Font.Height, foreground ? processIconSize : 0) + 2 * processRowPadding;
        }

        private void UpdateProcessDropDownHeight()
        {
            Rectangle field = cmbProcesses.RectangleToScreen(cmbProcesses.ClientRectangle);
            Rectangle workArea = Screen.FromControl(cmbProcesses).WorkingArea;
            int rowHeight = Math.Max(cmbProcesses.Font.Height, processIconSize) + 2 * processRowPadding;
            int available = Math.Max(field.Top - workArea.Top, workArea.Bottom - field.Bottom)
                - (int)(8 * layoutDensity);
            // Show about twenty icon rows, leaving some of the monitor visible.
            cmbProcesses.DropDownHeight = Math.Max(rowHeight + 2,
                Math.Min(20 * rowHeight + 2, Math.Min(workArea.Height * 2 / 3, available)));
        }

        private void UpdateProcessItemMetrics()
        {
            float scale = WindowDpi / 96f * uiZoom;
            int size = Math.Max(12, (int)Math.Round(24 * scale));
            int padding = Math.Max(2, (int)Math.Round(3 * scale));
            int height = cmbProcesses.Font.Height + 2 * padding;
            if (size == processIconSize && padding == processRowPadding && height == processRowHeight) return;
            processIconSize = size;
            processRowPadding = padding;
            processRowHeight = height;
            cmbProcesses.ItemHeight = height;
            for (int i = 0; i < cmbProcesses.Items.Count; i++)
                SendMessage(cmbProcesses.Handle, 0x0153 /* CB_SETITEMHEIGHT */, new IntPtr(i), new IntPtr(ProcessItemHeight(i)));
            cmbProcesses.Invalidate();
        }

        private void DrawProcessItem(object sender, DrawItemEventArgs args)
        {
            args.DrawBackground();
            if (args.Index < 0 || args.Index >= cmbProcesses.Items.Count) return;
            string entry = cmbProcesses.Items[args.Index].ToString();
            Rectangle textBounds = args.Bounds;
            textBounds.X += processRowPadding;
            textBounds.Width -= 2 * processRowPadding;
            if (foregroundProcessWindows.ContainsKey(entry) && (args.State & DrawItemState.ComboBoxEdit) == 0)
            {
                Icon icon;
                foregroundProcessIcons.TryGetValue(entry, out icon);
                args.Graphics.DrawIcon(icon ?? defaultProcessIcon, new Rectangle(textBounds.X,
                    args.Bounds.Y + (args.Bounds.Height - processIconSize) / 2, processIconSize, processIconSize));
                int inset = processIconSize + 2 * processRowPadding;
                textBounds.X += inset;
                textBounds.Width -= inset;
            }
            if (textBounds.Width > 0)
                TextRenderer.DrawText(args.Graphics, entry, cmbProcesses.Font, textBounds, args.ForeColor,
                    TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            args.DrawFocusRectangle();
        }

        private void RefreshForegroundProcessIcons(Dictionary<string, IntPtr> windows)
        {
            foregroundProcessWindows = windows;
            int generation = ++processIconGeneration;
            foreach (string oldEntry in foregroundProcessIcons.Keys.Where(entry => !windows.ContainsKey(entry)).ToArray())
            {
                foregroundProcessIcons[oldEntry]?.Dispose();
                foregroundProcessIcons.Remove(oldEntry);
            }
            var missing = windows.Where(entry => !foregroundProcessIcons.ContainsKey(entry.Key)).ToArray();
            if (missing.Length == 0) return;
            int dpi = WindowDpi;
            Task.Run(() =>
            {
                var loaded = new Dictionary<string, Icon>();
                foreach (var entry in missing) loaded.Add(entry.Key, LoadProcessIcon(entry.Key, entry.Value, dpi));
                try
                {
                    if (IsDisposed || Disposing || !IsHandleCreated)
                    {
                        foreach (Icon icon in loaded.Values) icon?.Dispose();
                        return;
                    }
                    BeginInvoke((Action)(() =>
                    {
                        if (IsDisposed || Disposing || generation != processIconGeneration)
                        {
                            foreach (Icon icon in loaded.Values) icon?.Dispose();
                            return;
                        }
                        foreach (var entry in loaded) foregroundProcessIcons.Add(entry.Key, entry.Value);
                        cmbProcesses.Invalidate();
                        ComboBoxInfo info;
                        if (cmbProcesses.DroppedDown && IsProcessWheelTarget(cmbProcesses.Handle, out info))
                            RedrawWindow(info.List, IntPtr.Zero, IntPtr.Zero, 0x0001 /* RDW_INVALIDATE */);
                    }));
                }
                catch (InvalidOperationException)
                {
                    foreach (Icon icon in loaded.Values) icon?.Dispose();
                }
            });
        }

        private static Icon LoadProcessIcon(string entry, IntPtr window, int dpi)
        {
            try
            {
                int pid = int.Parse(entry.Substring(entry.LastIndexOf('(') + 1).TrimEnd(')'));
                IntPtr process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
                if (process != IntPtr.Zero)
                {
                    try
                    {
                        var path = new StringBuilder(32768);
                        uint length = (uint)path.Capacity;
                        if (QueryFullProcessImageName(process, 0, path, ref length))
                        {
                            IntPtr large, small;
                            SHDefExtractIcon(path.ToString(), 0, 0, out large, out small, 128);
                            try { if (large != IntPtr.Zero) return (Icon)Icon.FromHandle(large).Clone(); }
                            finally
                            {
                                if (large != IntPtr.Zero) DestroyIcon(large);
                                if (small != IntPtr.Zero && small != large) DestroyIcon(small);
                            }
                        }
                    }
                    finally { CloseHandle(process); }
                }
                // An application can supply a window icon even without an executable icon.
                // Bound the wait so an unresponsive application cannot stall the worker.
                IntPtr windowIcon;
                if (SendMessageTimeout(window, 0x007F /* WM_GETICON */, new IntPtr(1), new IntPtr(dpi),
                    0x0002 /* SMTO_ABORTIFHUNG */, 50, out windowIcon) != IntPtr.Zero && windowIcon != IntPtr.Zero)
                    return (Icon)Icon.FromHandle(windowIcon).Clone();
            }
            catch (ArgumentException) { } // The process/window exited while its icon was being copied.
            catch (ExternalException) { }
            return null;
        }
    }
}
