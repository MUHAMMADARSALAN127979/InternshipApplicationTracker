using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using InternshipTracker.Business.Services;
using System.Threading.Tasks;

namespace InternshipTracker.UI.Forms;

public class StudentMyApplicationsForm : Form
{
    // ---------- Design tokens (shared with the other forms) ----------
    private static readonly Color Ink = Color.FromArgb(27, 42, 65);
    private static readonly Color Accent = Color.FromArgb(14, 138, 125);
    private static readonly Color AccentSoft = Color.FromArgb(224, 244, 241);
    private static readonly Color Background = Color.FromArgb(243, 245, 249);
    private static readonly Color CardBorder = Color.FromArgb(222, 228, 237);
    private static readonly Color TextColor = Color.FromArgb(55, 65, 81);
    private static readonly Color Muted = Color.FromArgb(107, 122, 144);

    private readonly StudentApplicationService _applicationService;
    private readonly int _userId;

    private readonly DataGridView _grid = new();
    private readonly Font _statusFont = new Font("Segoe UI Semibold", 10);

    public StudentMyApplicationsForm(
        StudentApplicationService applicationService,
        int userId)
    {
        _applicationService = applicationService;
        _userId = userId;

        InitializeForm();
        Load += StudentMyApplicationsForm_Load;

        // Release the font when the form is disposed (no Dispose override needed).
        Disposed += (_, _) => _statusFont.Dispose();
    }

    // =====================================================================
    //  DPI helpers
    // =====================================================================

    private static int S(Control control, int value)
    {
        return (int)Math.Round(value * control.DeviceDpi / 96.0);
    }

    private int S(int value) => S(this, value);

    // =====================================================================
    //  Styling only: everything below builds the interface
    // =====================================================================

    private void InitializeForm()
    {
        AutoScaleMode = AutoScaleMode.None;

        Text = "My Applications";
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Background;
        Font = new Font("Segoe UI", 9.5f);

        // Never open larger than the screen's working area.
        Rectangle area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Size = new Size(
            Math.Min(S(1100), area.Width - S(40)),
            Math.Min(S(680), area.Height - S(40)));
        MinimumSize = new Size(
            Math.Min(S(800), area.Width),
            Math.Min(S(500), area.Height));

        TableLayoutPanel root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            Padding = new Padding(S(32), S(26), S(32), S(28)),
            BackColor = Background
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildGridCard(), 0, 1);

        Controls.Add(root);
    }

    private Control BuildHeader()
    {
        FlowLayoutPanel header = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Background,
            Margin = new Padding(0, 0, 0, S(18)),
            Padding = Padding.Empty
        };

        Label heading = new Label
        {
            Text = "My internship applications",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 22),
            ForeColor = Ink,
            Margin = new Padding(0, 0, 0, S(2))
        };

        Label subtitle = new Label
        {
            Text = "Every internship you have applied to, with its current status.",
            AutoSize = true,
            Font = new Font("Segoe UI", 10),
            ForeColor = Muted,
            Margin = new Padding(S(3), 0, 0, 0)
        };

        header.Controls.Add(heading);
        header.Controls.Add(subtitle);
        return header;
    }

    private Control BuildGridCard()
    {
        CardPanel card = new CardPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = new Padding(S(22), S(18), S(22), S(20)),
            BackColor = Color.White
        };

        StyleGrid();
        card.Controls.Add(_grid);
        return card;
    }

    private void StyleGrid()
    {
        // Double buffering removes flicker while scrolling and resizing.
        typeof(DataGridView)
            .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(_grid, true);

        _grid.Dock = DockStyle.Fill;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.None;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.AutoSizeColumnsMode =
            DataGridViewAutoSizeColumnsMode.Fill;
        _grid.SelectionMode =
            DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;

        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeightSizeMode =
            DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.ColumnHeadersHeight = S(44);
        _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.RowTemplate.Height = S(44);
        _grid.GridColor = Color.FromArgb(232, 236, 242);

        _grid.ColumnHeadersDefaultCellStyle.BackColor = Background;
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Background;
        _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
        _grid.ColumnHeadersDefaultCellStyle.Font =
            new Font("Segoe UI Semibold", 9.5f);
        _grid.ColumnHeadersDefaultCellStyle.Alignment =
            DataGridViewContentAlignment.MiddleLeft;
        _grid.ColumnHeadersDefaultCellStyle.Padding =
            new Padding(S(10), 0, S(10), 0);

        _grid.DefaultCellStyle.BackColor = Color.White;
        _grid.DefaultCellStyle.Font = new Font("Segoe UI", 10);
        _grid.DefaultCellStyle.ForeColor = TextColor;
        _grid.DefaultCellStyle.SelectionBackColor = AccentSoft;
        _grid.DefaultCellStyle.SelectionForeColor = Ink;
        _grid.DefaultCellStyle.Padding = new Padding(S(10), 0, S(10), 0);

        // Readable headers and column widths once the data source is bound.
        _grid.DataBindingComplete += (_, _) => FormatColumns();

        // Colour the status text so progress is visible at a glance.
        _grid.CellFormatting += Grid_CellFormatting;
    }

    private void FormatColumns()
    {
        SetColumn("ApplicationID", "Application ID", 70);
        SetColumn("Internship", "Internship", 170);
        SetColumn("Company", "Company", 130);
        SetColumn("AppliedDate", "Applied date", 90);
        SetColumn("Status", "Status", 100);
    }

    private void SetColumn(string name, string header, float weight)
    {
        DataGridViewColumn? column = _grid.Columns[name];
        if (column == null)
            return;

        column.HeaderText = header;
        column.FillWeight = weight;
    }

    private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0)
            return;

        if (e.CellStyle == null ||
            _grid.Columns[e.ColumnIndex].Name != "Status" ||
            e.Value is not string status)
            return;

        Color color = GetStatusColor(status);
        e.CellStyle.ForeColor = color;
        e.CellStyle.SelectionForeColor = color;
        e.CellStyle.Font = _statusFont;
    }

    private static Color GetStatusColor(string status)
    {
        // Works for "UnderReview" and "Under Review" alike.
        string key = status.Replace(" ", string.Empty).ToLowerInvariant();

        return key switch
        {
            "selected" => Color.FromArgb(22, 128, 70),
            "rejected" => Color.FromArgb(176, 58, 58),
            "withdrawn" => Muted,
            "interviewscheduled" => Accent,
            "shortlisted" => Color.FromArgb(37, 99, 176),
            "underreview" => Color.FromArgb(176, 112, 16),
            _ => Ink
        };
    }

    private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
    {
        int d = Math.Max(2, radius * 2);
        GraphicsPath path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // =====================================================================
    //  Behaviour (unchanged)
    // =====================================================================

    private async void StudentMyApplicationsForm_Load(
        object? sender,
        EventArgs e)
    {
        await LoadApplicationsAsync();
    }

    private async Task LoadApplicationsAsync()
    {
        try
        {
            var applications =
                await _applicationService.GetMyApplicationsAsync(_userId);

            var rows = applications.Select(application => new
            {
                ApplicationID = application.Id,
                Internship = application.Internship?.Title ?? "N/A",
                Company = application.Internship?.Company?.CompanyName
                    ?? "N/A",
                AppliedDate = application.AppliedAt.ToLocalTime()
                    .ToString("dd-MMM-yyyy"),
                Status = application.Status.ToString()
            }).ToList();

            _grid.DataSource = rows;

            if (rows.Count == 0)
            {
                MessageBox.Show(
                    "You have not submitted any internship applications yet.",
                    "My Applications",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Unable to load your applications.\n\n" + ex.Message,
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    // =====================================================================
    //  Supporting control (painting only)
    // =====================================================================

    /// <summary>White rounded card with a hairline border.</summary>
    private sealed class CardPanel : Panel
    {
        public CardPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Background);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle body = new Rectangle(0, 0, Width - 1, Height - 1);
            using GraphicsPath path = RoundedRect(body, S(this, 14));
            using SolidBrush fill = new SolidBrush(Color.White);
            using Pen border = new Pen(CardBorder, 1f);

            g.FillPath(fill, path);
            g.DrawPath(border, path);
        }
    }
}
