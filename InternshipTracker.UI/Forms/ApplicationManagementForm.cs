using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using InternshipTracker.Business.Services;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;
using InternshipApplication = InternshipTracker.Domain.Entities.Application;

namespace InternshipTracker.UI.Forms;

public class ApplicationManagementForm : Form
{
    private readonly PlacementOfficerApplicationService _service;
    private readonly User _user;

    private DataGridView _applicationsGrid = new();
    private TextBox _remarksTextBox = new();
    private Label _messageLabel = new();

    public ApplicationManagementForm(PlacementOfficerApplicationService service, User user)
    {
        _service = service;
        _user = user;

        BuildForm();
        ApplyTheme(this);

        Shown += async (_, _) => await LoadApplicationsAsync();
    }

    private void BuildForm()
    {
        Text = "Internship Tracker | Manage Applications";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1200, 700);
        MinimumSize = new Size(950, 550);
        BackColor = Color.WhiteSmoke;

        var heading = new Label
        {
            Text = "Manage Applications",
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(25, 20)
        };

        _applicationsGrid = new DataGridView
        {
            Location = new Point(25, 80),
            Size = new Size(1130, 400),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoGenerateColumns = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        AddGridColumn("ApplicationId", "Application ID");
        AddGridColumn("StudentName", "Student Name");
        AddGridColumn("StudentNumber", "Student Number");
        AddGridColumn("InternshipTitle", "Internship");
        AddGridColumn("CompanyName", "Company");
        AddGridColumn("AppliedAt", "Applied Date");
        AddGridColumn("Status", "Status");

        var remarksLabel = new Label
        {
            Text = "Remarks:",
            Location = new Point(25, 500),
            AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };

        _remarksTextBox = new TextBox
        {
            Location = new Point(110, 495),
            Size = new Size(500, 30),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
        };

        var refreshButton = CreateButton("Refresh", 25, 550, Color.SteelBlue);
        var reviewButton = CreateButton("Mark Under Review", 140, 550, Color.DarkSlateBlue);
        var shortlistButton = CreateButton("Shortlist", 285, 550, Color.Teal);
        var rejectButton = CreateButton("Reject", 400, 550, Color.IndianRed);
        var selectButton = CreateButton("Select Candidate", 515, 550, Color.SeaGreen);

        _messageLabel = new Label
        {
            Location = new Point(25, 610),
            Size = new Size(1100, 30),
            Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            Font = new Font("Segoe UI", 9),
            ForeColor = Color.DarkSlateGray
        };

        refreshButton.Click += async (_, _) => await LoadApplicationsAsync();
        reviewButton.Click += async (_, _) => await ChangeStatusAsync(ApplicationStatus.UnderReview);
        shortlistButton.Click += async (_, _) => await ChangeStatusAsync(ApplicationStatus.Shortlisted);
        rejectButton.Click += async (_, _) => await ChangeStatusAsync(ApplicationStatus.Rejected);
        selectButton.Click += async (_, _) => await SelectCandidateAsync();

        Controls.AddRange(new Control[]
        {
            heading,
            _applicationsGrid,
            remarksLabel,
            _remarksTextBox,
            refreshButton,
            reviewButton,
            shortlistButton,
            rejectButton,
            selectButton,
            _messageLabel
        });
    }

    private void AddGridColumn(string propertyName, string header)
    {
        _applicationsGrid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = propertyName,
            HeaderText = header,
            Name = propertyName,
            ReadOnly = true
        });
    }

    private Button CreateButton(string text, int x, int y, Color color)
    {
        return new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(135, 40),
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
    }

    private async Task LoadApplicationsAsync()
    {
        try
        {
            _messageLabel.Text = "Loading applications...";

            var applications = await _service.GetAllApplicationsAsync();

            var rows = applications.Select(a => new ApplicationRow
            {
                Application = a,
                ApplicationId = a.Id,
                StudentName = a.Student?.User?.FullName ?? "Unknown",
                StudentNumber = a.Student?.StudentNumber ?? "Unknown",
                InternshipTitle = a.Internship?.Title ?? "Unknown",
                CompanyName = a.Internship?.Company?.CompanyName ?? "Unknown",
                AppliedAt = a.AppliedAt.ToLocalTime().ToString("dd-MMM-yyyy"),
                Status = a.Status.ToString()
            }).ToList();

            _applicationsGrid.DataSource = rows;

            _messageLabel.Text = $"Total applications: {rows.Count}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Loading Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

            _messageLabel.Text = "Could not load applications.";
        }
    }

    private InternshipApplication? GetSelectedApplication()
    {
        if (_applicationsGrid.CurrentRow?.DataBoundItem is ApplicationRow row)
        {
            return row.Application;
        }

        return null;
    }

    private async Task ChangeStatusAsync(ApplicationStatus newStatus)
    {
        var application = GetSelectedApplication();

        if (application == null)
        {
            MessageBox.Show("Please select an application first.", "No Application Selected",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            await _service.UpdateApplicationStatusAsync(
                application.Id,
                _user.Id,
                newStatus,
                _remarksTextBox.Text.Trim());

            MessageBox.Show($"Application status changed to {newStatus}.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            _remarksTextBox.Clear();

            await LoadApplicationsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Status Update Failed",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task SelectCandidateAsync()
    {
        var application = GetSelectedApplication();

        if (application == null)
        {
            MessageBox.Show("Please select an application first.", "No Application Selected",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirmation = MessageBox.Show(
            "Are you sure you want to select this candidate?",
            "Confirm Selection",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirmation != DialogResult.Yes)
            return;

        try
        {
            await _service.SelectApplicationAsync(
                application.Id,
                _user.Id,
                _remarksTextBox.Text.Trim());

            MessageBox.Show("Candidate selected successfully.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            _remarksTextBox.Clear();

            await LoadApplicationsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Selection Failed",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private class ApplicationRow
    {
        public InternshipApplication Application { get; set; } = null!;
        public int ApplicationId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string StudentNumber { get; set; } = string.Empty;
        public string InternshipTitle { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string AppliedAt { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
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
