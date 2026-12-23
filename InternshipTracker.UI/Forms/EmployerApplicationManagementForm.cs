using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using InternshipTracker.Business.Services;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.UI.Forms;

public class EmployerApplicationManagementForm : Form
{
    private readonly EmployerApplicationService _service;
    private readonly User _user;

    private readonly DataGridView _applicationsGrid = new();
    private readonly TextBox _coverLetterTextBox = new();
    private readonly Label _messageLabel = new();

    public EmployerApplicationManagementForm(EmployerApplicationService service, User user)
    {
        _service = service;
        _user = user;

        Text = "Employer - View Applications";
        Size = new Size(1100, 650);
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(900, 500);

        BuildInterface();
        ApplyTheme(this);

        Shown += async (_, _) => await LoadApplicationsAsync();
    }

    private void BuildInterface()
    {
        var heading = new Label
        {
            Text = "Applications Received",
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            Location = new Point(20, 15),
            AutoSize = true
        };

        _applicationsGrid.Location = new Point(20, 65);
        _applicationsGrid.Size = new Size(1040, 330);
        _applicationsGrid.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

        _applicationsGrid.ReadOnly = true;
        _applicationsGrid.AllowUserToAddRows = false;
        _applicationsGrid.AllowUserToDeleteRows = false;
        _applicationsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _applicationsGrid.MultiSelect = false;
        _applicationsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _applicationsGrid.SelectionChanged += ApplicationsGrid_SelectionChanged;

        var coverLetterLabel = new Label
        {
            Text = "Student Cover Letter:",
            Location = new Point(20, 415),
            AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };

        _coverLetterTextBox.Location = new Point(20, 445);
        _coverLetterTextBox.Size = new Size(1040, 100);
        _coverLetterTextBox.Multiline = true;
        _coverLetterTextBox.ReadOnly = true;
        _coverLetterTextBox.ScrollBars = ScrollBars.Vertical;
        _coverLetterTextBox.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

        var refreshButton = new Button
        {
            Text = "Refresh Applications",
            Location = new Point(20, 560),
            Size = new Size(180, 35),
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom
        };

        refreshButton.Click += async (_, _) => await LoadApplicationsAsync();

        _messageLabel.Location = new Point(220, 568);
        _messageLabel.AutoSize = true;
        _messageLabel.ForeColor = Color.DarkGreen;
        _messageLabel.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;

        Controls.AddRange(new Control[]
        {
            heading,
            _applicationsGrid,
            coverLetterLabel,
            _coverLetterTextBox,
            refreshButton,
            _messageLabel
        });
    }

    private async Task LoadApplicationsAsync()
    {
        try
        {
            _messageLabel.Text = "Loading applications...";

            var applications = await _service.GetMyApplicationsAsync(_user.Id);

            var rows = applications.Select(a => new
            {
                ApplicationId = a.Id,
                StudentName = a.Student.User.FullName,
                StudentEmail = a.Student.User.Email,
                InternshipTitle = a.Internship.Title,
                AppliedAt = a.AppliedAt.ToLocalTime(),
                Status = a.Status.ToString(),
                CoverLetter = a.CoverLetter ?? ""
            }).ToList();

            _applicationsGrid.DataSource = rows;

            if (_applicationsGrid.Columns["CoverLetter"] != null)
                _applicationsGrid.Columns["CoverLetter"].Visible = false;

            _coverLetterTextBox.Clear();

            _messageLabel.Text = rows.Count == 0
                ? "No applications received yet."
                : $"Total applications: {rows.Count}";
        }
        catch (Exception ex)
        {
            _messageLabel.ForeColor = Color.DarkRed;
            _messageLabel.Text = "Unable to load applications.";

            MessageBox.Show(ex.Message, "Application Loading Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplicationsGrid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_applicationsGrid.CurrentRow == null)
        {
            _coverLetterTextBox.Clear();
            return;
        }

        var coverLetter = _applicationsGrid.CurrentRow.Cells["CoverLetter"].Value;

        _coverLetterTextBox.Text = coverLetter?.ToString() ?? "";
    }

    // ---------- Theme (matches the dashboard) ----------

    private static readonly Color Navy = Color.FromArgb(17, 34, 58);
    private static readonly Color NavyHover = Color.FromArgb(30, 52, 84);
    private static readonly Color Accent = Color.FromArgb(14, 138, 125);
    private static readonly Color AccentDark = Color.FromArgb(11, 112, 102);
    private static readonly Color AccentSoft = Color.FromArgb(224, 244, 241);
    private static readonly Color Workspace = Color.FromArgb(243, 245, 249);
    private static readonly Color Border = Color.FromArgb(222, 228, 237);
    private static readonly Color Ink = Color.FromArgb(27, 42, 65);
    private static readonly Color Muted = Color.FromArgb(107, 122, 144);
    private static readonly Color Danger = Color.FromArgb(120, 52, 66);
    private static readonly Color DangerDark = Color.FromArgb(96, 40, 52);

    private static void ApplyTheme(Form form)
    {
        form.BackColor = Workspace;
        Style(form);
        AddHeader(form);
    }

    private static void Style(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            switch (c)
            {
                case Button b: StyleButton(b); continue;
                case DataGridView g: StyleGrid(g); continue;
                case NumericUpDown or ComboBox or DateTimePicker:
                    c.ForeColor = Ink;
                    continue;
                case TextBox t:
                    t.BackColor = Color.White;
                    t.ForeColor = Ink;
                    t.BorderStyle = BorderStyle.FixedSingle;
                    continue;
                case GroupBox box:
                    box.BackColor = Color.White;
                    box.ForeColor = Ink;
                    break;
                case Panel p when p.BorderStyle == BorderStyle.FixedSingle:
                    p.BackColor = Color.White;
                    p.BorderStyle = BorderStyle.None;
                    p.Paint += (_, e) =>
                    {
                        using Pen pen = new Pen(Border);
                        e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                    };
                    break;
                case Label l:
                    if (l.ForeColor == Color.Gray || l.ForeColor == Color.DimGray)
                        l.ForeColor = Muted;
                    else if (l.ForeColor != Color.Firebrick && l.ForeColor != Color.DarkGreen)
                        l.ForeColor = Ink;
                    continue;
            }

            Style(c);
        }
    }

    private static void StyleButton(Button b)
    {
        string text = b.Text.ToUpperInvariant();
        bool danger = new[] { "DELETE", "REJECT", "REVOKE", "DEACTIVATE" }.Any(text.Contains);
        bool secondary = text.StartsWith("REFRESH") || text.StartsWith("CLEAR");

        Color back = danger ? Danger : secondary ? Navy : Accent;

        b.UseVisualStyleBackColor = false;
        b.BackColor = back;
        b.ForeColor = Color.White;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = danger ? DangerDark : secondary ? NavyHover : AccentDark;
        b.Font = new Font("Segoe UI Semibold", b.Font.Size);
        b.Cursor = Cursors.Hand;
    }

    private static void StyleGrid(DataGridView g)
    {
        g.BackgroundColor = Color.White;
        g.BorderStyle = BorderStyle.None;
        g.GridColor = Border;
        g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        g.EnableHeadersVisualStyles = false;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        g.ColumnHeadersHeight = 36;
        g.RowTemplate.Height = 30;

        g.ColumnHeadersDefaultCellStyle.BackColor = Navy;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy;
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5f);

        g.DefaultCellStyle.BackColor = Color.White;
        g.DefaultCellStyle.ForeColor = Ink;
        g.DefaultCellStyle.SelectionBackColor = AccentSoft;
        g.DefaultCellStyle.SelectionForeColor = Ink;
        g.RowHeadersDefaultCellStyle.SelectionBackColor = Accent;
    }

    // Navy band behind the title, like the dashboard sidebar. Nothing below it moves.
    private static void AddHeader(Form form)
    {
        List<Label> titles = form.Controls.OfType<Label>().Where(l => l.Top < 90).ToList();
        if (titles.Count == 0) return;

        int contentTop = form.Controls.Cast<Control>()
            .Where(c => !(c is Label label && titles.Contains(label)))
            .Select(c => c.Top)
            .DefaultIfEmpty(100)
            .Min();

        Panel header = new Panel
        {
            Location = Point.Empty,
            Size = new Size(form.ClientSize.Width, contentTop - 8),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = Navy
        };

        header.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 3, BackColor = Accent });

        foreach (Label title in titles)
        {
            title.ForeColor = title.Font.Size >= 15 ? Color.White : Color.FromArgb(205, 215, 230);
            title.BackColor = Navy;
            if (title.Font.Size >= 15)
                title.Font = new Font("Segoe UI Semibold", title.Font.Size);
            header.Controls.Add(title);
            title.BringToFront();
        }

        form.Controls.Add(header);
    }
}
