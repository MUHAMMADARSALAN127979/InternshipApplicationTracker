using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using InternshipTracker.Business.Services;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;

namespace InternshipTracker.UI.Forms;

public class ScheduleInterviewForm : Form
{
    private readonly InterviewService _service;
    private readonly User _user;

    private DataGridView _applicationsGrid = new();
    private DateTimePicker _datePicker = new();
    private TextBox _locationTextBox = new();
    private TextBox _notesTextBox = new();
    private Label _messageLabel = new();

    public ScheduleInterviewForm(InterviewService service, User user)
    {
        _service = service;
        _user = user;

        BuildForm();
        ApplyTheme(this);

        Shown += async (_, _) => await LoadApplicationsAsync();
    }

    private void BuildForm()
    {
        Text = "Internship Tracker | Schedule Interviews";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1150, 750);
        MinimumSize = new Size(950, 650);
        BackColor = Color.WhiteSmoke;

        var heading = new Label
        {
            Text = "Schedule Interviews",
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(25, 20)
        };

        _applicationsGrid = new DataGridView
        {
            Location = new Point(25, 75),
            Size = new Size(1080, 300),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoGenerateColumns = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            BackgroundColor = Color.White,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };

        var dateLabel = new Label
        {
            Text = "Interview Date & Time:",
            Location = new Point(25, 405),
            AutoSize = true
        };

        _datePicker = new DateTimePicker
        {
            Location = new Point(200, 400),
            Size = new Size(260, 30),
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd-MMM-yyyy hh:mm tt",
            ShowUpDown = true,
            MinDate = DateTime.Now
        };

        var locationLabel = new Label
        {
            Text = " Meeting Details:",
            Location = new Point(25, 455),
            AutoSize = true
        };

        _locationTextBox = new TextBox
        {
            Location = new Point(200, 450),
            Size = new Size(450, 30),
            Anchor = AnchorStyles.Left | AnchorStyles.Right
        };

        var notesLabel = new Label
        {
            Text = "Notes:",
            Location = new Point(25, 505),
            AutoSize = true
        };

        _notesTextBox = new TextBox
        {
            Location = new Point(200, 500),
            Size = new Size(450, 70),
            Multiline = true,
            Anchor = AnchorStyles.Left | AnchorStyles.Right
        };

        var scheduleButton = new Button
        {
            Text = "Schedule Interview",
            Location = new Point(200, 590),
            Size = new Size(190, 45),
            BackColor = Color.SeaGreen,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand
        };

        var refreshButton = new Button
        {
            Text = "Refresh",
            Location = new Point(405, 590),
            Size = new Size(120, 45),
            BackColor = Color.SteelBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };

        _messageLabel = new Label
        {
            Location = new Point(25, 655),
            Size = new Size(1080, 30),
            ForeColor = Color.DarkSlateGray,
            Font = new Font("Segoe UI", 9)
        };

        scheduleButton.Click += async (_, _) => await ScheduleSelectedInterviewAsync();
        refreshButton.Click += async (_, _) => await LoadApplicationsAsync();

        Controls.AddRange(new Control[]
        {
            heading,
            _applicationsGrid,
            dateLabel,
            _datePicker,
            locationLabel,
            _locationTextBox,
            notesLabel,
            _notesTextBox,
            scheduleButton,
            refreshButton,
            _messageLabel
        });
    }

    private async Task LoadApplicationsAsync()
    {
        try
        {
            _messageLabel.Text = "Loading shortlisted applications...";

            var applications = await _service.GetShortlistedApplicationsAsync();

            var rows = applications.Select(a => new ApplicationRow
            {
                ApplicationId = a.Id,
                StudentName = a.Student?.User?.FullName ?? "Unknown",
                StudentNumber = a.Student?.StudentNumber ?? "Unknown",
                InternshipTitle = a.Internship?.Title ?? "Unknown",
                CompanyName = a.Internship?.Company?.CompanyName ?? "Unknown",
                Status = a.Status.ToString()
            }).ToList();

            _applicationsGrid.DataSource = rows;

            _messageLabel.Text = $"Shortlisted applications available: {rows.Count}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Loading Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

            _messageLabel.Text = "Could not load shortlisted applications.";
        }
    }

    private async Task ScheduleSelectedInterviewAsync()
    {
        if (_applicationsGrid.CurrentRow?.DataBoundItem is not ApplicationRow selected)
        {
            MessageBox.Show("Please select an application first.", "No Application Selected",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(_locationTextBox.Text))
        {
            MessageBox.Show("Please enter the interview location or meeting details.", "Location Required",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            DateTime localDateTime = DateTime.SpecifyKind(_datePicker.Value, DateTimeKind.Local);

            DateTime scheduledAt = localDateTime.ToUniversalTime();

            await _service.ScheduleInterviewAsync(
                selected.ApplicationId,
                _user.Id,
                scheduledAt,
                _locationTextBox.Text,
                _notesTextBox.Text);

            MessageBox.Show(
                "Interview scheduled successfully. Application status is now InterviewScheduled.",
                "Success",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            _locationTextBox.Clear();
            _notesTextBox.Clear();

            await LoadApplicationsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Scheduling Failed",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private class ApplicationRow
    {
        public int ApplicationId { get; set; }
        public string StudentName { get; set; } = string.Empty;
        public string StudentNumber { get; set; } = string.Empty;
        public string InternshipTitle { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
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
