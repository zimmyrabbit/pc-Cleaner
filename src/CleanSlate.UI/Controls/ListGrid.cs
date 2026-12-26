using System.ComponentModel;
using CleanSlate.UI.Theming;

namespace CleanSlate.UI.Controls;

public enum ColumnKind { Text, Size, Share, Status, Path }

// 읽기 전용 목록. 제목을 누르면 정렬되고, 체크는 클릭 또는 스페이스로 한다.
public sealed class ListGrid : DataGridView, IThemed
{
    private const string CheckColumn = "check";
    private int _hoverRow = -1;

    public string EmptyText { get; set; } = "";

    // 긴 내용을 줄임표로 자르지 않고 줄을 바꿔 다 보여준다.
    public bool WrapText { get; init; }
    public Func<string, Color> StatusColor { get; set; } = _ => Ui.Theme.TextPrimary;

    public event Action? CheckedChanged;
    public event Action<object>? ItemActivated;

    private sealed record RowItem(object Item, bool CanCheck, Action<bool>? SetChecked);

    public ListGrid()
    {
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        Margin = new Padding(0);
        Font = Ui.Font();
        ReadOnly = true;
        EditMode = DataGridViewEditMode.EditProgrammatically;
        AutoGenerateColumns = false;
        AllowUserToAddRows = false;
        AllowUserToDeleteRows = false;
        AllowUserToResizeRows = false;
        RowHeadersVisible = false;
        BorderStyle = BorderStyle.None;
        CellBorderStyle = DataGridViewCellBorderStyle.None;
        ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        EnableHeadersVisualStyles = false;
        SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        StandardTab = true;
    }

    public ListGrid AddCheckColumn()
    {
        Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = CheckColumn, HeaderText = "", ValueType = typeof(bool), SortMode = DataGridViewColumnSortMode.NotSortable,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None, Width = 44, Resizable = DataGridViewTriState.False
        });
        return this;
    }

    public ListGrid AddColumn(string header, int weight, int minWidth, ColumnKind kind = ColumnKind.Text)
    {
        var column = new DataGridViewTextBoxColumn { HeaderText = header, FillWeight = weight, MinimumWidth = minWidth, Tag = kind, SortMode = DataGridViewColumnSortMode.Automatic };
        if (kind == ColumnKind.Size)
        {
            column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        }
        // 경로는 띄어쓰기가 없어 줄이 바뀌지 않고 잘린다.
        if (kind == ColumnKind.Path)
            column.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
        Columns.Add(column);
        return this;
    }

    public void SetItems<T>(IEnumerable<T> items, Func<T, object?[]> cells, Func<T, bool>? isChecked = null, Action<T, bool>? setChecked = null, Func<T, bool>? canCheck = null) where T : notnull
    {
        var hasCheck = Columns.Contains(CheckColumn);
        var rows = items.Select(item =>
        {
            var values = cells(item);
            var row = new DataGridViewRow { Tag = new RowItem(item, hasCheck && (canCheck?.Invoke(item) ?? true), setChecked is null ? null : v => setChecked(item, v)) };
            row.CreateCells(this, hasCheck ? [isChecked?.Invoke(item) ?? false, .. values] : values);
            SetHeight(row);
            return row;
        }).ToArray();

        var (sorted, order) = (SortedColumn, SortOrder);
        SuspendLayout();
        Rows.Clear();
        Rows.AddRange(rows);
        if (sorted is not null)
            Sort(sorted, order == SortOrder.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending);
        ClearSelection();
        ResumeLayout();
        Invalidate();
    }

    public IEnumerable<T> Items<T>() => Rows.Cast<DataGridViewRow>().Select(r => (T)((RowItem)r.Tag!).Item);

    public T? Current<T>() where T : class => SelectedRows.Count > 0 ? ((RowItem)SelectedRows[0].Tag!).Item as T : null;

    public void CheckWhere<T>(Func<T, bool> shouldCheck)
    {
        foreach (DataGridViewRow row in Rows)
            SetChecked(row, shouldCheck((T)((RowItem)row.Tag!).Item));
        CheckedChanged?.Invoke();
    }

    private static void SetChecked(DataGridViewRow row, bool value)
    {
        var item = (RowItem)row.Tag!;
        if (!item.CanCheck)
            return;
        row.Cells[CheckColumn].Value = value;
        item.SetChecked?.Invoke(value);
    }

    private void ToggleRows(IReadOnlyCollection<DataGridViewRow> rows)
    {
        var checkable = rows.Where(r => ((RowItem)r.Tag!).CanCheck).ToList();
        if (checkable.Count == 0)
            return;

        var value = !checkable.All(r => (bool)r.Cells[CheckColumn].Value!);
        foreach (var row in checkable)
            SetChecked(row, value);
        InvalidateColumn(0);
        CheckedChanged?.Invoke();
    }

    protected override void OnCellMouseClick(DataGridViewCellMouseEventArgs e)
    {
        base.OnCellMouseClick(e);
        if (e.Button != MouseButtons.Left || e.ColumnIndex < 0 || Columns[e.ColumnIndex].Name != CheckColumn)
            return;

        ToggleRows(e.RowIndex < 0 ? Rows.Cast<DataGridViewRow>().ToList() : [Rows[e.RowIndex]]);
    }

    protected override void OnCellDoubleClick(DataGridViewCellEventArgs e)
    {
        base.OnCellDoubleClick(e);
        if (e.RowIndex >= 0 && Columns[e.ColumnIndex].Name != CheckColumn)
            ItemActivated?.Invoke(((RowItem)Rows[e.RowIndex].Tag!).Item);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space && Columns.Contains(CheckColumn))
        {
            ToggleRows(SelectedRows.Cast<DataGridViewRow>().ToList());
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter && Current<object>() is { } item)
        {
            ItemActivated?.Invoke(item);
            e.Handled = true;
        }
        else
        {
            base.OnKeyDown(e);
        }
    }

    protected override void OnCellMouseEnter(DataGridViewCellEventArgs e)
    {
        base.OnCellMouseEnter(e);
        SetHover(e.RowIndex);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        SetHover(-1);
    }

    private void SetHover(int row)
    {
        if (_hoverRow == row)
            return;
        if (_hoverRow >= 0 && _hoverRow < Rows.Count) InvalidateRow(_hoverRow);
        _hoverRow = row;
        if (_hoverRow >= 0 && _hoverRow < Rows.Count) InvalidateRow(_hoverRow);
    }

    protected override void OnCellFormatting(DataGridViewCellFormattingEventArgs e)
    {
        base.OnCellFormatting(e);
        if (e.RowIndex < 0 || e.CellStyle is null)
            return;

        if (e.RowIndex == _hoverRow)
            e.CellStyle.BackColor = Ui.Theme.Hover;

        if (Columns[e.ColumnIndex].Tag is ColumnKind.Size)
        {
            e.Value = e.Value is long size ? Ui.FormatSize(size) : "-";
            e.FormattingApplied = true;
        }
    }

    protected override void OnCellPainting(DataGridViewCellPaintingEventArgs e)
    {
        base.OnCellPainting(e);
        if (e.Handled || e.ColumnIndex < 0 || e.Graphics is null)
            return;

        var column = Columns[e.ColumnIndex];
        var isCheck = column.Name == CheckColumn;
        if (!isCheck && (e.RowIndex < 0 || column.Tag is not (ColumnKind.Share or ColumnKind.Status)))
        {
            e.Paint(e.ClipBounds, e.PaintParts & ~DataGridViewPaintParts.Focus);
            PaintRowLine(e);
            e.Handled = true;
            return;
        }

        e.Paint(e.ClipBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground);
        PaintRowLine(e);
        var bounds = e.CellBounds;
        var pad = LogicalToDeviceUnits(10);

        if (isCheck)
        {
            var canCheck = e.RowIndex < 0 ? Rows.Count > 0 : ((RowItem)Rows[e.RowIndex].Tag!).CanCheck;
            var isChecked = e.RowIndex >= 0 ? e.Value is true : AllChecked();
            PaintCheck(e.Graphics, bounds, isChecked, canCheck);
        }
        else if (column.Tag is ColumnKind.Share && e.Value is double share)
        {
            var height = LogicalToDeviceUnits(8);
            var track = new RectangleF(bounds.X + pad, bounds.Y + (bounds.Height - height) / 2F, bounds.Width - pad * 2, height);
            Ui.FillRounded(e.Graphics, Ui.Theme.SurfaceAlt, track, height / 2F);
            Ui.FillRounded(e.Graphics, Ui.Theme.Accent, track with { Width = Math.Max(height, (float)(track.Width * share)) }, height / 2F);
        }
        else if (e.Value is string status)
        {
            var color = StatusColor(status);
            var dot = LogicalToDeviceUnits(8);
            Ui.FillRounded(e.Graphics, color, new RectangleF(bounds.X + pad, bounds.Y + (bounds.Height - dot) / 2F, dot, dot), dot / 2F);
            var left = pad + dot + LogicalToDeviceUnits(6);
            TextRenderer.DrawText(e.Graphics, status, Font, new Rectangle(bounds.X + left, bounds.Y, bounds.Width - left, bounds.Height), color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        }

        e.Handled = true;
    }

    private void PaintRowLine(DataGridViewCellPaintingEventArgs e)
    {
        using var pen = new Pen(GridColor);
        e.Graphics!.DrawLine(pen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
    }

    private bool AllChecked()
    {
        var checkable = Rows.Cast<DataGridViewRow>().Where(r => ((RowItem)r.Tag!).CanCheck).ToList();
        return checkable.Count > 0 && checkable.All(r => r.Cells[CheckColumn].Value is true);
    }

    private void PaintCheck(Graphics g, Rectangle cell, bool isChecked, bool enabled)
    {
        var t = Ui.Theme;
        var size = LogicalToDeviceUnits(18);
        var box = new RectangleF(cell.X + (cell.Width - size) / 2, cell.Y + (cell.Height - size) / 2, size, size);
        var radius = LogicalToDeviceUnits(4);

        if (!enabled)
        {
            Ui.FillRounded(g, t.SurfaceAlt, box, radius);
            return;
        }

        if (isChecked)
        {
            Ui.FillRounded(g, t.Accent, box, radius);
            using var pen = new Pen(t.AccentText, LogicalToDeviceUnits(2)) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.DrawLines(pen, (PointF[])[new(box.X + size * 0.25F, box.Y + size * 0.52F), new(box.X + size * 0.43F, box.Y + size * 0.70F), new(box.X + size * 0.76F, box.Y + size * 0.32F)]);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.Default;
            return;
        }

        Ui.DrawRounded(g, t.TextSecondary, box, radius, LogicalToDeviceUnits(1));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Rows.Count == 0 && EmptyText.Length > 0)
            TextRenderer.DrawText(e.Graphics, EmptyText, Font, new Rectangle(0, ColumnHeadersHeight, Width, Height - ColumnHeadersHeight), Ui.Theme.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateMetrics();
        foreach (Control bar in Controls)
        {
            bar.HandleCreated += (_, _) => Ui.UseThemedScrollBars(bar);
            Ui.UseThemedScrollBars(bar);
        }
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateMetrics();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        UpdateMetrics();
    }

    // DataGridView는 배율이 바뀌어도 행 높이와 열 너비를 스스로 맞추지 않는다.
    private int _metricsDpi = 96;

    private void UpdateMetrics()
    {
        var height = TextRenderer.MeasureText("가", Font).Height + LogicalToDeviceUnits(18);
        RowTemplate.Height = height;
        ColumnHeadersHeight = height;
        foreach (DataGridViewRow row in Rows)
            SetHeight(row);

        if (!IsHandleCreated || _metricsDpi == DeviceDpi)
            return;

        foreach (DataGridViewColumn column in Columns)
        {
            if (column.AutoSizeMode == DataGridViewAutoSizeColumnMode.None)
                column.Width = column.Width * DeviceDpi / _metricsDpi;
            else
                column.MinimumWidth = column.MinimumWidth * DeviceDpi / _metricsDpi;
        }
        _metricsDpi = DeviceDpi;
    }

    private void SetHeight(DataGridViewRow row)
    {
        row.MinimumHeight = RowTemplate.Height;
        row.Height = RowTemplate.Height;
    }

    public void ApplyTheme(Theme theme)
    {
        var padding = new Padding(10, 0, 10, 0);
        AutoSizeRowsMode = WrapText ? DataGridViewAutoSizeRowsMode.AllCells : DataGridViewAutoSizeRowsMode.None;
        BackgroundColor = theme.Surface;
        GridColor = theme.Border;
        DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = theme.Surface, ForeColor = theme.TextPrimary, SelectionBackColor = theme.Selection, SelectionForeColor = theme.TextPrimary,
            Padding = WrapText ? new Padding(10, 6, 10, 6) : padding, Alignment = DataGridViewContentAlignment.MiddleLeft,
            WrapMode = WrapText ? DataGridViewTriState.True : DataGridViewTriState.False
        };
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = theme.SurfaceAlt, ForeColor = theme.TextSecondary, SelectionBackColor = theme.SurfaceAlt, SelectionForeColor = theme.TextSecondary,
            Padding = padding, Alignment = DataGridViewContentAlignment.MiddleLeft, WrapMode = DataGridViewTriState.False
        };
        foreach (Control bar in Controls)
            Ui.UseThemedScrollBars(bar);
    }
}
