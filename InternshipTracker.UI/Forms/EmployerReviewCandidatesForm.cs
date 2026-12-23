using System.Collections.Generic;
using System.Linq;
using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using InternshipTracker.Business.Services;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;
using InternshipApplication = InternshipTracker.Domain.Entities.Application;

namespace InternshipTracker.UI.Forms;

public class EmployerReviewCandidatesForm : Form
{
    private readonly EmployerApplicationService _service;
    private readonly User _user;

    private readonly DataGridView _candidatesGrid = new();
    private readonly TextBox _coverLetterTextBox = new();
    private readonly TextBox _remarksTextBox = new();
    private readonly ComboBox _statusComboBox = new();
    private readonly Label _messageLabel = new();

    private int? _selectedApplicationId;

    public EmployerReviewCandidatesForm(EmployerApplicationService service, User user)
    {
        _service = service;
        _user = user;

        InitializeUI();
        ApplyTheme(this);

        Shown += async (_, _) => await LoadCandidatesAsync();
    }

    private void InitializeUI()
    {
        Text = "Employer - Review Candidates";
        Size = new Size(1150, 720);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;

        var heading = new Label
        {
            Text = "Review Candidates",
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            Location = new Point(25, 20),
            AutoSize = true
        };

        _candidatesGrid.Location = new Point(25, 75);
        _candidatesGrid.Size = new Size(1080, 300);
        _candidatesGrid.ReadOnly = true;
        _candidatesGrid.AllowUserToAddRows = false;
        _candidatesGrid.AllowUserToDeleteRows = false;
        _candidatesGrid.RowHeadersVisible = false;
        _candidatesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _candidatesGrid.MultiSelect = false;
        _candidatesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _candidatesGrid.Columns.Add("ApplicationId", "Application ID");
        _candidatesGrid.Columns.Add("StudentName", "Student Name");
        _candidatesGrid.Columns.Add("Email", "Email");
        _candidatesGrid.Columns.Add("Internship", "Internship");
        _candidatesGrid.Columns.Add("AppliedAt", "Applied Date");
        _candidatesGrid.Columns.Add("Status", "Status");

        _candidatesGrid.SelectionChanged += CandidatesGrid_SelectionChanged;
        _candidatesGrid.CellClick += CandidatesGrid_CellClick;

        var coverLabel = new Label
        {
            Text = "Candidate Cover Letter",
            Location = new Point(25, 395),
            AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };

        _coverLetterTextBox.Location = new Point(25, 425);
        _coverLetterTextBox.Size = new Size(520, 100);
        _coverLetterTextBox.Multiline = true;
        _coverLetterTextBox.ReadOnly = true;
        _coverLetterTextBox.ScrollBars = ScrollBars.Vertical;

        var remarksLabel = new Label
        {
            Text = "Review Remarks",
            Location = new Point(580, 395),
            AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };

        _remarksTextBox.Location = new Point(580, 425);
        _remarksTextBox.Size = new Size(525, 65);
        _remarksTextBox.Multiline = true;

        var statusLabel = new Label
        {
            Text = "Application Status",
            Location = new Point(580, 505),
            AutoSize = true
        };

        _statusComboBox.Location = new Point(580, 530);
        _statusComboBox.Size = new Size(250, 30);
        _statusComboBox.DropDownStyle = ComboBoxStyle.DropDownList;

        _statusComboBox.Items.AddRange(new object[]
        {
            ApplicationStatus.UnderReview,
            ApplicationStatus.Shortlisted,
            ApplicationStatus.Rejected
        });

        var reviewButton = new Button
        {
            Text = "Update Review",
            Location = new Point(580, 580),
            Size = new Size(150, 40),
            BackColor = Color.SteelBlue,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        reviewButton.Click += async (_, _) => await UpdateReviewAsync();

        var selectButton = new Button
        {
            Text = "Select Candidate",
            Location = new Point(745, 580),
            Size = new Size(160, 40),
            BackColor = Color.SeaGreen,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };

        selectButton.Click += async (_, _) => await SelectCandidateAsync();

        var refreshButton = new Button
        {
            Text = "Refresh",
            Location = new Point(920, 580),
            Size = new Size(100, 40)
        };

        refreshButton.Click += async (_, _) => await LoadCandidatesAsync();

        _messageLabel.Location = new Point(25, 635);
        _messageLabel.Size = new Size(1080, 30);
        _messageLabel.ForeColor = Color.DarkGreen;

        Controls.AddRange(new Control[]
        {
            heading,
            _candidatesGrid,
            coverLabel,
            _coverLetterTextBox,
            remarksLabel,
            _remarksTextBox,
            statusLabel,
            _statusComboBox,
            reviewButton,
            selectButton,
            refreshButton,
            _messageLabel
        });
    }

    private async Task LoadCandidatesAsync()
    {
        try
        {
            _selectedApplicationId = null;

            _coverLetterTextBox.Clear();
            _remarksTextBox.Clear();
            _statusComboBox.SelectedIndex = -1;

            _candidatesGrid.Rows.Clear();

            var applications = await _service.GetMyApplicationsAsync(_user.Id);

            foreach (var application in applications)
            {
                string studentName = application.Student?.User?.FullName ?? "Unknown";
                string email = application.Student?.User?.Email ?? "Unknown";

                int rowIndex = _candidatesGrid.Rows.Add(
                    application.Id,
                    studentName,
                    email,
                    application.Internship?.Title ?? "Unknown",
                    application.AppliedAt.ToString("dd-MMM-yyyy"),
                    application.Status.ToString());

                _candidatesGrid.Rows[rowIndex].Tag = application;
            }

            _messageLabel.Text =
                $"Loaded {_candidatesGrid.Rows.Count} applications. Select a row to review.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Loading Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void CandidatesGrid_SelectionChanged(object? sender, EventArgs e)
    {
        DisplaySelectedCandidate();
    }

    private void CandidatesGrid_CellClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0)
            return;

        DisplaySelectedCandidate();
    }

    private void DisplaySelectedCandidate()
    {
        var currentRow = _candidatesGrid.CurrentRow;

        if (currentRow == null)
            return;

        var application = currentRow.Tag as InternshipApplication;

        if (application == null)
            return;

        _selectedApplicationId = application.Id;

        _coverLetterTextBox.Text = string.IsNullOrWhiteSpace(application.CoverLetter)
            ? "No cover letter provided."
            : application.CoverLetter;

        _remarksTextBox.Clear();

        _statusComboBox.SelectedItem = application.Status;

        _messageLabel.Text = $"Selected Application ID: {application.Id}";
    }

    private async Task UpdateReviewAsync()
    {
        // Do not call DisplaySelectedCandidate() here.
        // It would overwrite the status selected by the employer.

        if (_selectedApplicationId == null)
        {
            MessageBox.Show("Please select a candidate first.", "No Candidate Selected",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        if (_statusComboBox.SelectedItem == null)
        {
            MessageBox.Show("Please select an application status.", "Status Required",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var employerProfile = _user.EmployerProfile;

        if (employerProfile == null)
        {
            MessageBox.Show("Employer profile could not be loaded. Please log out and log in again.",
                "Profile Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            var status = (ApplicationStatus)_statusComboBox.SelectedItem;

            await _service.ReviewApplicationAsync(
                _selectedApplicationId.Value,
                employerProfile.CompanyId,
                _user.Id,
                status,
                _remarksTextBox.Text);

            MessageBox.Show("Candidate review updated successfully.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            await LoadCandidatesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Review Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task SelectCandidateAsync()
    {
        if (_selectedApplicationId == null)
        {
            MessageBox.Show("Please select a candidate first.", "No Candidate Selected",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var employerProfile = _user.EmployerProfile;

        if (employerProfile == null)
        {
            MessageBox.Show("Employer profile could not be loaded. Please log out and log in again.",
                "Profile Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var confirm = MessageBox.Show(
            "Are you sure you want to select this candidate?",
            "Confirm Selection",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes)
            return;

        try
        {
            await _service.SelectCandidateAsync(
                _selectedApplicationId.Value,
                employerProfile.CompanyId,
                _user.Id,
                _remarksTextBox.Text);

            MessageBox.Show("Candidate selected successfully.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            await LoadCandidatesAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Selection Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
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
