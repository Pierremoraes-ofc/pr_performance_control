using FontAwesome.Sharp;
using Master.Controls;
using Master.Services;

namespace Master.Forms;

internal sealed partial class AuxiliaryTaskbarForm
{
    private sealed class MenuRows : Control
    {
        private readonly ThemedScrollPanel _scroll;
        private readonly Color _accent, _iconColor;
        private readonly int _rowHeight;
        private readonly Action<MenuEntry> _invoke;
        private readonly Dictionary<MenuEntry, Bitmap> _images = [];
        private IReadOnlyList<MenuEntry> _entries = [];
        private int _selection = -1;
        private int _hover = -1;

        public MenuRows(ThemedScrollPanel scroll, Color surface, Color ink, Color accent, Color iconColor, int rowHeight, Action<MenuEntry> invoke)
        {
            _scroll = scroll;
            _accent = accent;
            _iconColor = iconColor;
            _rowHeight = rowHeight;
            _invoke = invoke;
            BackColor = surface;
            ForeColor = ink;
            TabStop = true;
            AccessibleRole = AccessibleRole.List;
            AccessibleName = "Itens do menu";
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint | ControlStyles.Selectable, true);
        }

        public void SetEntries(IReadOnlyList<MenuEntry> entries)
        {
            _entries = entries.Count == 0 ? [new("Nenhum resultado.")] : entries;
            _selection = _entries[0].Run == null ? -1 : 0;
            _hover = -1;
            _scroll.Content.Height = _rowHeight * _entries.Count;
            _scroll.SetOffset(0);
            Invalidate();
        }

        public void InvokeSelection()
        {
            if (_selection >= 0 && _selection < _entries.Count) _invoke(_entries[_selection]);
        }

        protected override bool IsInputKey(Keys keyData) =>
            (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown ||
            base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Enter)
            {
                InvokeSelection();
                e.SuppressKeyPress = true;
                return;
            }
            int page = Math.Max(1, _scroll.ClientSize.Height / _rowHeight - 1);
            int next = e.KeyCode switch
            {
                Keys.Down => _selection + 1, Keys.Up => _selection - 1,
                Keys.Home => 0, Keys.End => _entries.Count - 1,
                Keys.PageUp => _selection - page, Keys.PageDown => _selection + page, _ => int.MinValue
            };
            if (next == int.MinValue || _entries.Count == 0) return;
            _selection = Math.Clamp(next, 0, _entries.Count - 1);
            _scroll.EnsureRangeVisible(_selection * _rowHeight, _rowHeight);
            Invalidate();
            e.SuppressKeyPress = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = RowAt(e.Location);
            if (_hover == index) return;
            _hover = index;
            Cursor = index >= 0 && _entries[index].Run != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hover = -1;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            int index = RowAt(e.Location);
            if (e.Button != MouseButtons.Left || index < 0) return;
            _selection = index;
            InvokeSelection();
        }

        private int RowAt(Point point) =>
            ClientRectangle.Contains(point) && point.Y / _rowHeight < _entries.Count ? point.Y / _rowHeight : -1;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            int first = Math.Max(0, e.ClipRectangle.Top / _rowHeight);
            int end = Math.Min(_entries.Count, (e.ClipRectangle.Bottom + _rowHeight - 1) / _rowHeight);
            using var selected = new SolidBrush(Blend(BackColor, _accent, .24f));
            using var stripe = new SolidBrush(Blend(BackColor, ForeColor, .035f));
            int imageSize = Math.Clamp(Font.Height, 16, 24);
            for (int i = first; i < end; i++)
            {
                var row = new Rectangle(2, i * _rowHeight + 1, Math.Max(1, Width - 7), _rowHeight - 2);
                var entry = _entries[i];
                if (entry.Run != null && (i == _hover || Focused && i == _selection)) e.Graphics.FillRectangle(selected, row);
                else if (i % 2 != 0) e.Graphics.FillRectangle(stripe, row);
                int inset = row.Left + 8;
                if (!_images.TryGetValue(entry, out var icon))
                {
                    Bitmap? fileIcon = entry.Link == null ? null : ShortcutTargets.LoadIcon(entry.Link, allowInstalledApp: true);
                    icon = fileIcon ?? entry.Icon.ToBitmap(_iconColor, imageSize);
                    _images.Add(entry, icon);
                }
                float ratio = Math.Min((float)imageSize / icon.Width, (float)imageSize / icon.Height);
                float w = icon.Width * ratio, h = icon.Height * ratio;
                e.Graphics.DrawImage(icon, inset + (imageSize - w) / 2, row.Top + (row.Height - h) / 2, w, h);
                int textLeft = inset + imageSize + 10;
                var text = new Rectangle(textLeft, row.Top, Math.Max(1, row.Right - textLeft - 5), row.Height);
                TextRenderer.DrawText(e.Graphics, entry.Name, Font, text, ForeColor, TextFormatFlags.EndEllipsis |
                    TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                foreach (var image in _images.Values) image.Dispose();
                _images.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
