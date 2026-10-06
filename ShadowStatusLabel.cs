using System.Drawing;
using System.Windows.Forms;

namespace Zenbeau_Injector
{
    internal sealed class ShadowStatusLabel : Label
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            OnPaintBackground(e);

            TextFormatFlags flags = TextFormatFlags.Left
                | TextFormatFlags.Top
                | TextFormatFlags.NoPadding
                | TextFormatFlags.WordBreak
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.PreserveGraphicsClipping;

            if (!UseMnemonic)
                flags |= TextFormatFlags.NoPrefix;

            Rectangle shadowBounds = ClientRectangle;
            shadowBounds.Offset(1, 1);

            TextRenderer.DrawText(e.Graphics, Text, Font, shadowBounds, Color.Black, flags);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor, flags);
        }
    }
}
