using System.Runtime.InteropServices;

namespace SideSnap;

internal sealed class RegionOverlay : Form
{
    private readonly Bitmap desktop;
    private readonly Rectangle virtualBounds;
    private Point start;
    private bool dragging;
    private Rectangle selection;
    private Rectangle saveButton;
    private Rectangle cancelButton;
    private readonly Font textFont = new("Microsoft YaHei UI", 10f);
    public Rectangle SelectedRegion { get; private set; }

    public RegionOverlay(Bitmap desktop, Rectangle virtualBounds)
    {
        this.desktop = desktop;
        this.virtualBounds = virtualBounds;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = virtualBounds;
        TopMost = true;
        ShowInTaskbar = false;
        KeyPreview = true;
        Cursor = Cursors.Cross;
        DoubleBuffered = true;
        Text = "SideSnap · 选择截图区域";
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Bounds = virtualBounds;
        Activate();
        Focus();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        e.Cancel = true;
        base.OnDpiChanged(e);
    }

    protected override void WndProc(ref Message message)
    {
        base.WndProc(ref message);
        if (message.Msg == 0x0024 && message.LParam != IntPtr.Zero) // WM_GETMINMAXINFO
        {
            // Windows otherwise restricts a borderless form to one monitor's tracking size.
            var limits = Marshal.PtrToStructure<MinMaxInfo>(message.LParam);
            limits.MaxTrackSize = new Point(Math.Max(limits.MaxTrackSize.X, virtualBounds.Width), Math.Max(limits.MaxTrackSize.Y, virtualBounds.Height));
            Marshal.StructureToPtr(limits, message.LParam, false);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public Point Reserved;
        public Point MaxSize;
        public Point MaxPosition;
        public Point MinTrackSize;
        public Point MaxTrackSize;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.DrawImageUnscaled(desktop, 0, 0);
        using var dim = new SolidBrush(Color.FromArgb(145, 10, 16, 30));
        using var outside = new Region(ClientRectangle);
        if (SelectionGeometry.IsUsable(selection)) outside.Exclude(selection);
        g.FillRegion(dim, outside);
        if (SelectionGeometry.IsUsable(selection))
        {
            using var border = new Pen(Color.FromArgb(79, 202, 255), 2);
            g.DrawRectangle(border, selection.X, selection.Y, selection.Width - 1, selection.Height - 1);
            DrawSelectionToolbar(g);
        }
        else
        {
            saveButton = cancelButton = Rectangle.Empty;
            var monitor = Screen.FromPoint(Cursor.Position).Bounds;
            int x = Math.Clamp(monitor.Left - virtualBounds.Left + (monitor.Width - 520) / 2, 0, Math.Max(0, ClientSize.Width - 520));
            int y = Math.Clamp(monitor.Top - virtualBounds.Top + 40, 0, Math.Max(0, ClientSize.Height - 90));
            var help = new Rectangle(x, y, Math.Min(520, ClientSize.Width), 74);
            using var card = new SolidBrush(Color.FromArgb(245, 24, 32, 48));
            g.FillRectangle(card, help);
            TextRenderer.DrawText(g, "拖动鼠标选择区域 · Enter 保存 · Esc / 右键取消", textFont, help, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private void DrawSelectionToolbar(Graphics g)
    {
        const int width = 270;
        const int height = 40;
        int x = Math.Clamp(selection.Right - width, 0, Math.Max(0, ClientSize.Width - width));
        int y = selection.Bottom + 10;
        if (y + height > ClientSize.Height) y = Math.Max(0, selection.Top - height - 10);
        var panel = new Rectangle(x, y, width, height);
        using var card = new SolidBrush(Color.FromArgb(245, 24, 32, 48));
        g.FillRectangle(card, panel);
        TextRenderer.DrawText(g, $"{selection.Width} × {selection.Height}", textFont, new Rectangle(x + 10, y, 124, height), Color.White, TextFormatFlags.VerticalCenter);
        if (!dragging)
        {
            saveButton = new Rectangle(x + 139, y + 4, 58, height - 8);
            cancelButton = new Rectangle(x + 201, y + 4, 62, height - 8);
            using var blue = new SolidBrush(Color.FromArgb(36, 111, 220));
            g.FillRectangle(blue, saveButton);
            TextRenderer.DrawText(g, "保存", textFont, saveButton, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "取消", textFont, cancelButton, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        else saveButton = cancelButton = Rectangle.Empty;
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right) { Cancel(); return; }
        if (e.Button != MouseButtons.Left) return;
        if (saveButton.Contains(e.Location)) { Confirm(); return; }
        if (cancelButton.Contains(e.Location)) { Cancel(); return; }
        dragging = true;
        Capture = true;
        start = SelectionGeometry.Clamp(e.Location, ClientRectangle);
        selection = Rectangle.Empty;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!dragging) return;
        selection = SelectionGeometry.Between(start, SelectionGeometry.Clamp(e.Location, ClientRectangle), ClientRectangle);
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (!dragging || e.Button != MouseButtons.Left) return;
        selection = SelectionGeometry.Between(start, SelectionGeometry.Clamp(e.Location, ClientRectangle), ClientRectangle);
        dragging = false;
        Capture = false;
        Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { Cancel(); return true; }
        if (keyData == Keys.Enter) { Confirm(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void Confirm()
    {
        if (dragging || !SelectionGeometry.IsUsable(selection)) return;
        SelectedRegion = selection;
        DialogResult = DialogResult.OK;
        Close();
    }

    private void Cancel()
    {
        DialogResult = DialogResult.Cancel;
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) textFont.Dispose();
        base.Dispose(disposing);
    }
}
