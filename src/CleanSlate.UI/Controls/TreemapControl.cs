using CleanSlate.Core.Models;
using CleanSlate.UI.Theming;

namespace CleanSlate.UI.Controls;

// 단순 재귀 이분 분할 트리맵 — 정렬된 목록을 합이 반반에 가깝게 둘로 나눠 긴 쪽 축을 자르고 재귀한다.
public sealed class TreemapControl : Control, IThemed
{
    private List<FolderDiff> _items = [];
    private readonly List<(RectangleF Bounds, FolderDiff Item)> _cells = [];
    private readonly ToolTip _toolTip = new();
    private FolderDiff? _hovered;
    private static Theme _theme => Ui.Theme;

    public event Action<FolderDiff>? ItemActivated;

    public TreemapControl()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
    }

    public void SetData(List<FolderDiff> items)
    {
        _items = items.OrderByDescending(i => i.CurrentSizeBytes).ToList();
        Invalidate();
    }

    public void ApplyTheme(Theme theme) => BackColor = theme.Background;

    private FolderDiff? ItemAt(Point point) => _cells.FirstOrDefault(c => c.Bounds.Contains(point)).Item;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var item = ItemAt(e.Location);
        if (item == _hovered)
            return;
        _hovered = item;
        _toolTip.SetToolTip(this, item is null ? "" : $"{item.Path}\n{Ui.FormatSize(item.CurrentSizeBytes)}");
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        if (ItemAt(PointToClient(MousePosition)) is { } item)
            ItemActivated?.Invoke(item);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _toolTip.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(_theme.Background);

        _cells.Clear();
        if (_items.Count == 0)
            return;

        LayoutCells(e.Graphics, _items, new RectangleF(1, 1, Width - 2, Height - 2));
    }

    private void LayoutCells(Graphics g, List<FolderDiff> items, RectangleF rect)
    {
        if (items.Count == 0 || rect.Width < 1 || rect.Height < 1)
            return;

        if (items.Count == 1)
        {
            DrawCell(g, rect, items[0]);
            return;
        }

        var total = items.Sum(i => Math.Max(i.CurrentSizeBytes, 1));
        long running = 0;
        var splitIndex = 1;
        var bestDiff = long.MaxValue;

        for (var i = 0; i < items.Count - 1; i++)
        {
            running += Math.Max(items[i].CurrentSizeBytes, 1);
            var diff = Math.Abs(total - 2 * running);
            if (diff < bestDiff)
            {
                bestDiff = diff;
                splitIndex = i + 1;
            }
        }

        var first = items.Take(splitIndex).ToList();
        var second = items.Skip(splitIndex).ToList();
        var firstSum = first.Sum(i => Math.Max(i.CurrentSizeBytes, 1));
        var fraction = (double)firstSum / total;

        if (rect.Width >= rect.Height)
        {
            var w = (float)(rect.Width * fraction);
            LayoutCells(g, first, new RectangleF(rect.X, rect.Y, w, rect.Height));
            LayoutCells(g, second, new RectangleF(rect.X + w, rect.Y, rect.Width - w, rect.Height));
        }
        else
        {
            var h = (float)(rect.Height * fraction);
            LayoutCells(g, first, new RectangleF(rect.X, rect.Y, rect.Width, h));
            LayoutCells(g, second, new RectangleF(rect.X, rect.Y + h, rect.Width, rect.Height - h));
        }
    }

    private void DrawCell(Graphics g, RectangleF rect, FolderDiff item)
    {
        _cells.Add((rect, item));
        var gap = LogicalToDeviceUnits(1);
        Ui.FillRounded(g, CellColor(item), RectangleF.Inflate(rect, -gap, -gap), LogicalToDeviceUnits(4));

        if (rect.Width < LogicalToDeviceUnits(60) || rect.Height < Font.Height * 2 + LogicalToDeviceUnits(12))
            return;

        var name = Path.GetFileName(item.Path);
        if (string.IsNullOrEmpty(name)) name = item.Path;
        var pad = LogicalToDeviceUnits(8);
        var textRect = Rectangle.Round(RectangleF.Inflate(rect, -pad, -pad));
        TextRenderer.DrawText(g, $"{name}\n{Ui.FormatSize(item.CurrentSizeBytes)}", Font, textRect, Color.White,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    // 큰 폴더일수록 진하게.
    private Color CellColor(FolderDiff item)
    {
        var share = Math.Sqrt((double)item.CurrentSizeBytes / Math.Max(1, _items[0].CurrentSizeBytes));
        var (low, high) = (Color.FromArgb(62, 76, 98), Color.FromArgb(41, 98, 206));
        return Color.FromArgb(Mix(low.R, high.R), Mix(low.G, high.G), Mix(low.B, high.B));

        int Mix(int a, int b) => (int)(a + (b - a) * share);
    }
}
