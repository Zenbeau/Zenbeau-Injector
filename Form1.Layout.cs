using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Zenbeau_Injector
{
    public partial class Form1 : IMessageFilter
    {
        private Panel responsiveLayout;
        private Panel layoutViewport;
        private Label processPreview;
        private Label zoomIndicator;
        private Button zoomOut, zoomIn, zoomReset;
        private float uiZoom = 1;
        private int wheelZoomDelta;
        private readonly Dictionary<Control, Font> originalLayoutFonts = new Dictionary<Control, Font>();
        private readonly Dictionary<Control, Font> resizedLayoutFonts = new Dictionary<Control, Font>();
        private readonly List<Control> layoutControls = new List<Control>();
        private int initialLayoutDpi;
        private float layoutDensity;
        private bool updatingLayout, layoutUpdateQueued, dpiLayoutSuspended, dpiRedrawSuspended;
        private int minimumSizeDpi;
        private object[] dpiProcessItems;
        private int dpiProcessSelection, dpiProcessCaret, dpiProcessSelectionLength;
        private string dpiProcessText;
        private bool dpiWasUpdatingSelection;
        private bool isWindowMoving;

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr window, IntPtr rectangle, IntPtr region, uint flags);

        private int WindowDpi => IsHandleCreated ? (int)GetDpiForWindow(Handle) : DeviceDpi;

        private void InitializeResponsiveLayout()
        {
            initialLayoutDpi = DeviceDpi;
            layoutDensity = DeviceDpi / 96f;
            DoubleBuffered = true;
            foreach (Control control in Controls)
                if (!(control is Panel))
                    originalLayoutFonts.Add(control, (Font)control.Font.Clone());

            SuspendLayout();
            // One content panel: each control is measured and positioned once.
            // Nested AutoSize tables otherwise reflow each other during DPI changes.
            responsiveLayout = new Panel { Dock = DockStyle.Top, Name = "responsiveLayout" };
            var existingControls = new Control[Controls.Count];
            Controls.CopyTo(existingControls, 0);
            foreach (Control control in existingControls)
            {
                control.Dock = DockStyle.None;
                control.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                control.AutoSize = false;
                responsiveLayout.Controls.Add(control);
            }
            txtFilePath.Multiline = true;
            txtFilePath.WordWrap = true;
            selectedProcessPicture = new PictureBox { Name = "selectedProcessPicture", Visible = false };
            selectedProcessPicture.Paint += (sender, args) => args.Graphics.DrawIcon(
                selectedProcessIcon ?? defaultProcessIcon, selectedProcessPicture.ClientRectangle);
            responsiveLayout.Controls.Add(selectedProcessPicture);
            cmbProcesses.TextChanged += (sender, args) =>
            {
                if (!isUpdatingProcessSelection && cmbProcesses.Text != selectedProcessIconEntry) UpdateSelectedProcessIcon(null);
            };
            processPreview = new ShadowStatusLabel
            {
                AutoSize = false, UseMnemonic = false, DrawShadow = false,
                Name = "processPreview", Font = cmbProcesses.Font
            };
            originalLayoutFonts.Add(processPreview, (Font)cmbProcesses.Font.Clone());
            responsiveLayout.Controls.Add(processPreview);

            zoomIndicator = new Label { Text = "Zoom: 100%", Name = "zoomIndicator" };
            zoomOut = new Button { Text = "−", Name = "zoomOut" };
            zoomIn = new Button { Text = "+", Name = "zoomIn" };
            zoomReset = new Button { Text = "Reset", Name = "zoomReset" };
            zoomOut.Click += (sender, args) => SetUiZoom(uiZoom - 0.1f);
            zoomIn.Click += (sender, args) => SetUiZoom(uiZoom + 0.1f);
            zoomReset.Click += (sender, args) => SetUiZoom(1);
            foreach (Control control in new Control[] { zoomIndicator, zoomOut, zoomIn, zoomReset })
            {
                control.Font = txtFilePath.Font;
                originalLayoutFonts.Add(control, (Font)control.Font.Clone());
                responsiveLayout.Controls.Add(control);
            }
            layoutViewport = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Name = "layoutViewport" };
            layoutViewport.Controls.Add(responsiveLayout);
            Controls.Add(layoutViewport);
            TrackLayoutControls(this);
            Shown += (sender, args) => UpdateResponsiveLayout();

            if (components == null) components = new System.ComponentModel.Container();
            injectHotkeyTooltip = new ToolTip(components) { AutoPopDelay = 20000, ShowAlways = true };
            UpdateInjectHotkeyTooltip();
            btnInject.EnabledChanged += (sender, args) =>
            {
                pnlInjectAccent.BackColor = btnInject.Enabled ? Color.Crimson : Color.Gray;
                btnInject.Invalidate();
            };
            btnInject.Paint += (sender, args) =>
            {
                if (btnInject.Enabled) return;
                // The native theme barely changes the disabled background. Give
                // the whole button a distinct grey state, including its accent.
                args.Graphics.Clear(Color.FromArgb(190, 190, 190));
                ControlPaint.DrawBorder(args.Graphics, btnInject.ClientRectangle,
                    Color.Gray, ButtonBorderStyle.Solid);
                TextRenderer.DrawText(args.Graphics, btnInject.Text, btnInject.Font,
                    btnInject.ClientRectangle, Color.FromArgb(85, 85, 85),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            };
            var details = new ToolTip(components) { AutoPopDelay = 20000, ShowAlways = true };
            foreach (Control control in new Control[] { lblWatchStatus, lblProcessStatus, lblDllStatus, cmbProcesses })
            {
                if (control is Label) ((Label)control).UseMnemonic = false;
                details.SetToolTip(control, control.Text);
                control.TextChanged += (sender, args) =>
                {
                    var changedControl = (Control)sender;
                    if (!IsDisposed && !Disposing && !changedControl.IsDisposed && changedControl.FindForm() == this)
                        details.SetToolTip(changedControl, changedControl.Text);
                };
            }
            var filePathDetails = new ToolTip(components) { ShowAlways = true };
            txtFilePath.MouseEnter += (sender, args) =>
            {
                if (!string.IsNullOrWhiteSpace(txtFilePath.Text))
                    filePathDetails.Show(txtFilePath.Text, txtFilePath,
                        (int)(12 * layoutDensity), txtFilePath.Height + (int)(4 * layoutDensity), 20000);
            };
            txtFilePath.MouseLeave += (sender, args) => filePathDetails.Hide(txtFilePath);
            foreach (Control control in new Control[] { txtFilePath, cmbProcesses, lblWatchStatus, lblProcessStatus, lblDllStatus })
                control.TextChanged += (sender, args) => RequestResponsiveLayout();
            ClientSizeChanged += (sender, args) => RequestResponsiveLayout();
            layoutViewport.ClientSizeChanged += (sender, args) => RequestResponsiveLayout();
            Application.AddMessageFilter(this);
            Disposed += (sender, args) =>
            {
                Application.RemoveMessageFilter(this);
                processWatchTimer.Dispose();
                runtimeStatusTimer.Dispose();
                injectHotkeyTimer.Dispose();
                StopMonitoringFavoriteProcess();
                foreach (Font font in resizedLayoutFonts.Values) font.Dispose();
                foreach (Font font in originalLayoutFonts.Values) font.Dispose();
            };
            UpdateResponsiveLayout();
            ResumeLayout(true);
        }

        private void SetUiZoom(float zoom)
        {
            uiZoom = (float)Math.Round(Math.Max(0.5f, Math.Min(2.5f, zoom)), 2);
            UpdateResponsiveLayout();
        }

        private void ApplyUiFonts(int dpi)
        {
            foreach (var entry in originalLayoutFonts)
            {
                float size = entry.Value.SizeInPoints * dpi / initialLayoutDpi * uiZoom;
                if (Math.Abs(entry.Key.Font.SizeInPoints - size) < 0.01f) continue;
                Font previous;
                resizedLayoutFonts.TryGetValue(entry.Key, out previous);
                var font = new Font(entry.Value.FontFamily, size, entry.Value.Style);
                entry.Key.Font = font;
                resizedLayoutFonts[entry.Key] = font;
                previous?.Dispose();
            }
        }

        private void TrackLayoutControls(Control control)
        {
            layoutControls.Add(control);
            control.DpiChangedBeforeParent += (sender, args) =>
            {
                if (!dpiLayoutSuspended)
                {
                    dpiLayoutSuspended = true;
                    foreach (Control item in layoutControls) item.SuspendLayout();
                    cmbProcesses.BeginUpdate();
                    // The native dropdown rescales every item synchronously. Keep
                    // its model while emptying the hidden list during that work.
                    if (isWindowMoving && !cmbProcesses.DroppedDown && dpiProcessItems == null && cmbProcesses.Items.Count > 0)
                    {
                        dpiProcessItems = new object[cmbProcesses.Items.Count];
                        cmbProcesses.Items.CopyTo(dpiProcessItems, 0);
                        dpiProcessSelection = cmbProcesses.SelectedIndex;
                        dpiProcessText = cmbProcesses.Text;
                        dpiProcessCaret = cmbProcesses.SelectionStart;
                        dpiProcessSelectionLength = cmbProcesses.SelectionLength;
                        dpiWasUpdatingSelection = isUpdatingProcessSelection;
                        isUpdatingProcessSelection = true;
                        cmbProcesses.Items.Clear();
                    }
                    if (Visible)
                    {
                        // Keep the top-level frame visible and movable throughout.
                        dpiRedrawSuspended = true;
                        SendMessage(layoutViewport.Handle, 0x000B, IntPtr.Zero, IntPtr.Zero);
                    }
                }
                RequestResponsiveLayout();
            };
            foreach (Control child in control.Controls) TrackLayoutControls(child);
        }

        private void RequestResponsiveLayout()
        {
            if (updatingLayout || layoutUpdateQueued || !IsHandleCreated || IsDisposed || Disposing) return;
            layoutUpdateQueued = true;
            BeginInvoke((Action)(() =>
            {
                layoutUpdateQueued = false;
                if (!IsDisposed && !Disposing) UpdateResponsiveLayout();
            }));
        }

        bool IMessageFilter.PreFilterMessage(ref Message message)
        {
            if (message.Msg != 0x020A) return false;
            ComboBoxInfo comboInfo;
            bool processTarget = IsProcessWheelTarget(message.HWnd, out comboInfo);
            int delta = (short)((message.WParam.ToInt64() >> 16) & 0xffff);
            if ((message.WParam.ToInt64() & 0x0008) == 0 && (ModifierKeys & Keys.Control) == 0)
            {
                if (!processTarget) return false;
                ScrollProcessList(delta, comboInfo.List);
                return true;
            }
            Control target = Control.FromChildHandle(message.HWnd);
            if (!processTarget && (target == null || target.FindForm() != this)) return false;
            wheelZoomDelta += delta;
            int steps = wheelZoomDelta / 120;
            wheelZoomDelta %= 120;
            if (steps != 0) SetUiZoom(uiZoom + steps * 0.1f);
            return true;
        }

        protected override bool ProcessCmdKey(ref Message message, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Add) || keyData == (Keys.Control | Keys.Oemplus)) SetUiZoom(uiZoom + 0.1f);
            else if (keyData == (Keys.Control | Keys.Subtract) || keyData == (Keys.Control | Keys.OemMinus)) SetUiZoom(uiZoom - 0.1f);
            else if (keyData == (Keys.Control | Keys.D0) || keyData == (Keys.Control | Keys.NumPad0)) SetUiZoom(1);
            else return base.ProcessCmdKey(ref message, keyData);
            return true;
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            RequestResponsiveLayout();
        }

        protected override void OnResizeBegin(EventArgs e)
        {
            isWindowMoving = true;
            base.OnResizeBegin(e);
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            isWindowMoving = false;
            cmbProcesses.BeginUpdate();
            try { RestoreProcessItemsAfterDpiChange(); }
            finally { cmbProcesses.EndUpdate(); }
            base.OnResizeEnd(e);
            UpdateRuntimeStatus();
        }

        private void UpdateResponsiveLayout()
        {
            if (responsiveLayout == null || updatingLayout || WindowState == FormWindowState.Minimized) return;
            updatingLayout = true;
            int viewportWidth = Math.Max(1, layoutViewport.ClientSize.Width);
            if (!dpiLayoutSuspended)
                foreach (Control control in layoutControls) control.SuspendLayout();
            try
            {
                int dpi = WindowDpi;
                layoutDensity = dpi / 96f;
                ApplyUiFonts(dpi);
                RestoreProcessItemsAfterDpiChange();
                UpdateProcessItemMetrics();
                if (minimumSizeDpi != dpi)
                {
                    minimumSizeDpi = dpi;
                    MinimumSize = SizeFromClientSize(new Size(
                        (int)Math.Ceiling(420 * layoutDensity), (int)Math.Ceiling(320 * layoutDensity)));
                }
                int gap = Math.Max(3, (int)(8 * layoutDensity));
                int width = Math.Max(1, viewportWidth - 2 * gap);
                int y = gap;
                Button[] buttons = { btnRefresh, btnBrowse, btnInject };
                Panel[] accents = { pnlRefreshAccent, pnlBrowseAccent, pnlInjectAccent };
                float[] shares = { 0.45f, 0.30f, 0.25f };
                int buttonSpace = Math.Max(3, width - 2 * gap);
                int[] buttonWidths = { (int)(buttonSpace * shares[0]), (int)(buttonSpace * shares[1]), 0 };
                buttonWidths[2] = Math.Max(1, buttonSpace - buttonWidths[0] - buttonWidths[1]);
                int actionHeight = (int)(42 * layoutDensity);
                bool stackActions = false;
                for (int i = 0; i < buttons.Length; i++)
                {
                    foreach (string word in buttons[i].Text.Split(' '))
                        if (TextRenderer.MeasureText(word, buttons[i].Font).Width + 16 * layoutDensity > buttonWidths[i])
                            stackActions = true;
                    actionHeight = Math.Max(actionHeight, ShadowStatusLabel.WrappedHeight(buttons[i].Text,
                        buttons[i].Font, Math.Max(1, buttonWidths[i] - (int)(16 * layoutDensity))) + (int)(18 * layoutDensity));
                }
                int x = gap, accentHeight = Math.Max(1, (int)(4 * layoutDensity));
                for (int i = 0; i < buttons.Length; i++)
                {
                    int buttonWidth = stackActions ? width : Math.Max(1, buttonWidths[i]);
                    int height = stackActions ? Math.Max((int)(42 * layoutDensity),
                        ShadowStatusLabel.WrappedHeight(buttons[i].Text, buttons[i].Font,
                            Math.Max(1, width - (int)(16 * layoutDensity))) + (int)(18 * layoutDensity)) : actionHeight;
                    buttons[i].SetBounds(x, y, buttonWidth, height);
                    accents[i].SetBounds(x, y + height, buttonWidth, accentHeight);
                    if (stackActions) y += height + accentHeight + gap;
                    else x += buttonWidth + gap;
                }
                if (!stackActions) y += actionHeight + accentHeight + gap;
                bool stacked = width < 650 * layoutDensity * uiZoom;
                y = LayoutField(label_path, txtFilePath, y, gap, width, stacked);
                y = LayoutField(label_processes, cmbProcesses, y, gap, width, stacked);
                processPreview.Visible = TextRenderer.MeasureText(cmbProcesses.Text, cmbProcesses.Font).Width > cmbProcesses.Width - 24 * layoutDensity;
                processPreview.Text = cmbProcesses.Text;
                if (processPreview.Visible)
                {
                    int height = ShadowStatusLabel.WrappedHeight(processPreview.Text, processPreview.Font, width - 2);
                    processPreview.SetBounds(gap, y, width, height);
                    y += height + gap;
                }
                int checkHeight = ShadowStatusLabel.WrappedHeight(chkWatchProcess.Text, chkWatchProcess.Font,
                    Math.Max(1, width - (int)(24 * layoutDensity)));
                // Keep blank space in this row outside the checkbox's click target.
                int checkWidth = Math.Min(width, chkWatchProcess.GetPreferredSize(Size.Empty).Width);
                chkWatchProcess.SetBounds(gap, y, checkWidth, checkHeight);
                y += checkHeight + gap;
                foreach (Label status in new[] { lblWatchStatus, lblProcessStatus, lblDllStatus })
                {
                    int height = ShadowStatusLabel.WrappedHeight(status.Text, status.Font, width - 2);
                    status.SetBounds(gap, y, width, height);
                    y += height + gap;
                }
                zoomIndicator.Text = "Zoom: " + (int)Math.Round(uiZoom * 100) + "% (Ctrl + wheel)";
                x = gap;
                int lineHeight = 0;
                foreach (Control control in new Control[] { zoomIndicator, zoomOut, zoomIn, zoomReset })
                {
                    int textWidth = TextRenderer.MeasureText(control.Text, control.Font).Width;
                    int controlWidth = Math.Min(width, Math.Max((int)(30 * layoutDensity), textWidth + (control is Button ? (int)(20 * layoutDensity) : 2)));
                    int controlHeight = control is Button ? Math.Max((int)(30 * layoutDensity), control.Font.Height + (int)(12 * layoutDensity))
                        : ShadowStatusLabel.WrappedHeight(control.Text, control.Font, controlWidth - 2);
                    if (x > gap && x + controlWidth > gap + width)
                    {
                        x = gap;
                        y += lineHeight + gap;
                        lineHeight = 0;
                    }
                    control.SetBounds(x, y, controlWidth, controlHeight);
                    x += controlWidth + gap;
                    lineHeight = Math.Max(lineHeight, controlHeight);
                }
                responsiveLayout.Width = viewportWidth;
                responsiveLayout.Height = y + lineHeight + gap;
                cmbProcesses.DropDownWidth = Math.Max(cmbProcesses.Width, (int)(420 * layoutDensity));
                UpdateProcessDropDownHeight();
            }
            finally
            {
                for (int i = layoutControls.Count - 1; i >= 0; i--)
                    layoutControls[i].ResumeLayout(layoutControls[i].HasChildren);
                if (dpiLayoutSuspended) cmbProcesses.EndUpdate();
                dpiLayoutSuspended = false;
                if (dpiRedrawSuspended)
                {
                    dpiRedrawSuspended = false;
                    SendMessage(layoutViewport.Handle, 0x000B, new IntPtr(1), IntPtr.Zero);
                    RedrawWindow(layoutViewport.Handle, IntPtr.Zero, IntPtr.Zero, 0x0085 /* RDW_INVALIDATE | RDW_ERASE | RDW_ALLCHILDREN */);
                }
                updatingLayout = false;
                if (layoutViewport.ClientSize.Width != viewportWidth) RequestResponsiveLayout();
            }
        }

        private void RestoreProcessItemsAfterDpiChange()
        {
            if (dpiProcessItems == null) return;
            if (isWindowMoving)
            {
                // Windows owns the mouse until the move loop ends. The closed
                // dropdown needs only its current entry while crossing monitors.
                if (cmbProcesses.Items.Count == 0 && dpiProcessSelection >= 0)
                {
                    cmbProcesses.Items.Add(dpiProcessItems[dpiProcessSelection]);
                    cmbProcesses.SelectedIndex = 0;
                }
                cmbProcesses.Text = dpiProcessText;
                return;
            }
            try
            {
                cmbProcesses.Items.Clear();
                cmbProcesses.Items.AddRange(dpiProcessItems);
                cmbProcesses.SelectedIndex = dpiProcessSelection;
                cmbProcesses.Text = dpiProcessText;
                cmbProcesses.SelectionStart = dpiProcessCaret;
                cmbProcesses.SelectionLength = dpiProcessSelectionLength;
            }
            finally
            {
                dpiProcessItems = null;
                isUpdatingProcessSelection = dpiWasUpdatingSelection;
            }
        }

        private int LayoutField(Label label, Control field, int y, int gap, int width, bool stacked)
        {
            int labelWidth = Math.Min(width, TextRenderer.MeasureText(label.Text, label.Font).Width);
            int labelHeight = ShadowStatusLabel.WrappedHeight(label.Text, label.Font, (stacked ? width : labelWidth) - 2);
            label.SetBounds(gap, y, stacked ? width : labelWidth, labelHeight);
            int fieldX = stacked ? gap : gap + labelWidth + gap;
            int fieldY = stacked ? y + labelHeight + gap / 2 : y;
            int fieldWidth = Math.Max(1, width - (fieldX - gap));
            TextBox textBox = field as TextBox;
            int fieldHeight;
            if (textBox != null)
            {
                field.Width = fieldWidth;
                int lines = textBox.GetLineFromCharIndex(Math.Max(0, textBox.TextLength - 1)) + 1;
                fieldHeight = Math.Max(1, lines) * textBox.Font.Height + (int)(8 * layoutDensity);
            }
            else fieldHeight = cmbProcesses.PreferredHeight;
            if (field == cmbProcesses && selectedProcessIconEntry != null)
            {
                int rowHeight = Math.Max(fieldHeight, processIconSize);
                selectedProcessPicture.SetBounds(fieldX, fieldY + (rowHeight - processIconSize) / 2,
                    processIconSize, processIconSize);
                int inset = processIconSize + gap;
                fieldX += inset;
                fieldWidth = Math.Max(1, fieldWidth - inset);
                field.SetBounds(fieldX, fieldY + (rowHeight - fieldHeight) / 2, fieldWidth, fieldHeight);
                return Math.Max(y + labelHeight, fieldY + rowHeight) + gap;
            }
            field.SetBounds(fieldX, fieldY, fieldWidth, fieldHeight);
            return Math.Max(y + labelHeight, fieldY + field.Height) + gap;
        }
    }
}
