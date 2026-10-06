using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Zenbeau_Injector
{
    public partial class Form1
    {
        private TableLayoutPanel responsiveLayout;
        private TableLayoutPanel pathRow;
        private TableLayoutPanel processRow;
        private readonly Dictionary<Control, Font> originalLayoutFonts = new Dictionary<Control, Font>();
        private readonly Dictionary<Control, Font> resizedLayoutFonts = new Dictionary<Control, Font>();
        private Size initialLayoutSize;
        private float layoutDensity;
        private float lastFontScale = -1;
        private bool updatingLayout;

        private void InitializeResponsiveLayout()
        {
            initialLayoutSize = ClientSize;
            layoutDensity = btnBrowse.Font.SizeInPoints / 14.14286f;
            DoubleBuffered = true;
            MinimumSize = SizeFromClientSize(new Size(
                (int)Math.Ceiling(420 * layoutDensity), (int)Math.Ceiling(320 * layoutDensity)));

            foreach (Control control in Controls)
                originalLayoutFonts.Add(control, control.Font);

            SuspendLayout();
            responsiveLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 8,
                Margin = Padding.Empty
            };
            responsiveLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            responsiveLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62));
            for (int row = 1; row <= 3; row++)
                responsiveLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            for (int row = 4; row <= 6; row++)
                responsiveLayout.RowStyles.Add(new RowStyle(SizeType.Absolute));
            // Keep spare height below the statuses instead of between them.
            responsiveLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var actions = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
            actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            actions.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            AddAction(actions, btnRefresh, pnlRefreshAccent, 0);
            AddAction(actions, btnBrowse, pnlBrowseAccent, 1);
            AddAction(actions, btnInject, pnlInjectAccent, 2);
            responsiveLayout.Controls.Add(actions, 0, 0);

            pathRow = CreateFieldRow(label_path, txtFilePath);
            processRow = CreateFieldRow(label_processes, cmbProcesses);
            responsiveLayout.Controls.Add(pathRow, 0, 1);
            responsiveLayout.Controls.Add(processRow, 0, 2);
            chkWatchProcess.Dock = DockStyle.Fill;
            responsiveLayout.Controls.Add(chkWatchProcess, 0, 3);
            Label[] statuses = { lblWatchStatus, lblProcessStatus, lblDllStatus };
            for (int index = 0; index < statuses.Length; index++)
            {
                statuses[index].AutoSize = false;
                statuses[index].Dock = DockStyle.Fill;
                statuses[index].UseMnemonic = false;
                responsiveLayout.Controls.Add(statuses[index], 0, index + 4);
            }
            Controls.Add(responsiveLayout);
            if (components == null)
                components = new System.ComponentModel.Container();
            var details = new ToolTip(components) { AutoPopDelay = 20000, ShowAlways = true };
            foreach (Control control in new Control[] { lblWatchStatus, lblProcessStatus, lblDllStatus, cmbProcesses })
            {
                details.SetToolTip(control, control.Text);
                control.TextChanged += (sender, args) =>
                {
                    var changedControl = (Control)sender;
                    details.SetToolTip(changedControl, changedControl.Text);
                };
            }
            // Show the path immediately on entry instead of relying on the
            // native textbox's automatic tooltip tracking and hover delay.
            var filePathDetails = new ToolTip(components) { ShowAlways = true };
            txtFilePath.MouseEnter += (sender, args) =>
            {
                if (!string.IsNullOrWhiteSpace(txtFilePath.Text))
                    filePathDetails.Show(txtFilePath.Text, txtFilePath,
                        12, txtFilePath.Height + 4, 20000);
            };
            txtFilePath.MouseLeave += (sender, args) => filePathDetails.Hide(txtFilePath);
            ClientSizeChanged += (sender, args) => UpdateResponsiveLayout();
            Disposed += (sender, args) =>
            {
                foreach (Font font in resizedLayoutFonts.Values)
                    font.Dispose();
            };
            UpdateResponsiveLayout();
            ResumeLayout(true);
        }

        private static void AddAction(TableLayoutPanel actions, Button button, Panel accent, int column)
        {
            var container = new Panel { Dock = DockStyle.Fill, Margin = new Padding(4) };
            button.Dock = DockStyle.Fill;
            accent.Dock = DockStyle.Bottom;
            container.Controls.Add(button);
            container.Controls.Add(accent);
            actions.Controls.Add(container, column, 0);
        }

        private static TableLayoutPanel CreateFieldRow(Label label, Control field)
        {
            var row = new TableLayoutPanel
            {
                AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top, ColumnCount = 2, RowCount = 2, Margin = Padding.Empty
            };
            row.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            row.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            label.Anchor = AnchorStyles.Left;
            field.Dock = DockStyle.Top;
            row.Controls.Add(label, 0, 0);
            row.Controls.Add(field, 1, 0);
            return row;
        }

        private void UpdateResponsiveLayout()
        {
            if (responsiveLayout == null || updatingLayout || WindowState == FormWindowState.Minimized)
                return;
            updatingLayout = true;
            responsiveLayout.SuspendLayout();
            try
            {
                // Condense spacing and text together, while keeping small windows readable.
                float scale = (float)Math.Round(Math.Min(1, Math.Min(
                    (double)ClientSize.Width / initialLayoutSize.Width,
                    (double)ClientSize.Height / initialLayoutSize.Height)), 2);
                if (scale != lastFontScale)
                {
                    foreach (var entry in originalLayoutFonts)
                    {
                        Font previous;
                        resizedLayoutFonts.TryGetValue(entry.Key, out previous);
                        float size = Math.Max(9 * layoutDensity, entry.Value.SizeInPoints * scale);
                        // WinForms keeps the old Font when an equal Font is assigned.
                        // Keep it alive when the readable minimum leaves its size unchanged.
                        if (previous != null && Math.Abs(previous.SizeInPoints - size) < 0.01f)
                            continue;
                        var font = new Font(entry.Value.FontFamily,
                            size, entry.Value.Style);
                        entry.Key.Font = font;
                        resizedLayoutFonts[entry.Key] = font;
                        previous?.Dispose();
                    }
                    lastFontScale = scale;
                }
                int gap = Math.Max(3, (int)(10 * layoutDensity * scale));
                responsiveLayout.Padding = new Padding(gap);
                responsiveLayout.RowStyles[0].Height = Math.Max(
                    (int)(42 * layoutDensity), btnRefresh.Font.Height * 2 + gap);
                foreach (Control control in originalLayoutFonts.Keys)
                    control.Margin = new Padding(gap / 2);
                Label[] statuses = { lblWatchStatus, lblProcessStatus, lblDllStatus };
                for (int index = 0; index < statuses.Length; index++)
                    responsiveLayout.RowStyles[index + 4].Height = statuses[index].Font.Height + gap + 2;
                bool stacked = ClientSize.Width < 650 * layoutDensity;
                ReflowField(pathRow, txtFilePath, stacked);
                ReflowField(processRow, cmbProcesses, stacked);
                // The dropdown can show long process names even when the field is narrow.
                cmbProcesses.DropDownWidth = Math.Max(cmbProcesses.Width, (int)(420 * layoutDensity));
            }
            finally
            {
                responsiveLayout.ResumeLayout(true);
                updatingLayout = false;
            }
        }

        private static void ReflowField(TableLayoutPanel row, Control field, bool stacked)
        {
            row.SuspendLayout();
            row.ColumnStyles[0].SizeType = stacked ? SizeType.Percent : SizeType.AutoSize;
            row.ColumnStyles[0].Width = stacked ? 100 : 0;
            row.ColumnStyles[1].SizeType = stacked ? SizeType.Absolute : SizeType.Percent;
            row.ColumnStyles[1].Width = stacked ? 0 : 100;
            row.SetCellPosition(field, new TableLayoutPanelCellPosition(stacked ? 0 : 1, stacked ? 1 : 0));
            row.ResumeLayout(true);
        }
    }
}
