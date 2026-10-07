using System.Drawing;
using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Zenbeau_Injector
{
    internal sealed class ShadowStatusLabel : Label
    {
        internal bool DrawShadow { get; set; } = true;
        private sealed class WrappedLayout
        {
            internal string Text;
            internal int Height;
        }
        private static readonly Dictionary<Tuple<string, string, float, FontStyle, int>, WrappedLayout> wrapCache
            = new Dictionary<Tuple<string, string, float, FontStyle, int>, WrappedLayout>();

        private static Tuple<string, string, float, FontStyle, int> WrapKey(string text, Font font, int width)
        {
            return Tuple.Create(text ?? string.Empty, font.FontFamily.Name, font.SizeInPoints, font.Style, width);
        }

        internal static string WrapText(string text, Font font, int width)
        {
            var key = WrapKey(text, font, width);
            WrappedLayout cached;
            if (wrapCache.TryGetValue(key, out cached)) return cached.Text;
            Size nativeSize = TextRenderer.MeasureText(text ?? string.Empty, font,
                new Size(Math.Max(1, width), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            if (nativeSize.Width <= Math.Max(1, width))
            {
                if (wrapCache.Count >= 256) wrapCache.Clear();
                wrapCache[key] = new WrappedLayout { Text = text ?? string.Empty, Height = nativeSize.Height + 2 };
                return text ?? string.Empty;
            }
            // Only split characters when a filename/token is wider than the row.
            var lines = new List<string>();
            foreach (string paragraph in (text ?? string.Empty).Replace("\r", "").Split('\n'))
            {
                string remaining = paragraph;
                while (remaining.Length > 0)
                {
                    int low = 1, high = remaining.Length, fit = 1;
                    while (low <= high)
                    {
                        int count = (low + high) / 2;
                        int measured = TextRenderer.MeasureText(remaining.Substring(0, count), font,
                            Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine).Width;
                        if (measured <= Math.Max(1, width)) { fit = count; low = count + 1; }
                        else high = count - 1;
                    }
                    if (fit < remaining.Length)
                    {
                        int space = remaining.LastIndexOf(' ', fit - 1, fit);
                        if (space > 0) fit = space;
                    }
                    lines.Add(remaining.Substring(0, fit).TrimEnd());
                    remaining = remaining.Substring(fit).TrimStart();
                }
                if (paragraph.Length == 0) lines.Add(string.Empty);
            }
            string wrapped = string.Join("\n", lines);
            if (wrapCache.Count >= 256) wrapCache.Clear();
            wrapCache[key] = new WrappedLayout
            {
                Text = wrapped,
                Height = TextRenderer.MeasureText(wrapped, font, Size.Empty,
                    TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Height + 2
            };
            return wrapped;
        }

        internal static int WrappedHeight(string text, Font font, int width)
        {
            WrapText(text, font, width);
            return wrapCache[WrapKey(text, font, width)].Height;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TextFormatFlags flags = TextFormatFlags.Left
                | TextFormatFlags.Top
                | TextFormatFlags.NoPadding
                | TextFormatFlags.WordBreak
                | TextFormatFlags.PreserveGraphicsClipping;

            if (!UseMnemonic)
                flags |= TextFormatFlags.NoPrefix;

            Rectangle shadowBounds = ClientRectangle;
            shadowBounds.Offset(1, 1);

            string wrapped = WrapText(Text, Font, Math.Max(1, ClientSize.Width - 2));
            if (DrawShadow)
                TextRenderer.DrawText(e.Graphics, wrapped, Font, shadowBounds, Color.Black, flags);
            TextRenderer.DrawText(e.Graphics, wrapped, Font, ClientRectangle, ForeColor, flags);
        }
    }
}
