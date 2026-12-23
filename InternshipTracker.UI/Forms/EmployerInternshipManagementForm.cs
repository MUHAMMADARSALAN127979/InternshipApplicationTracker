using System.Collections.Generic;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using InternshipTracker.Business.Services;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.UI.Forms;

public class EmployerInternshipManagementForm : Form
{
    private readonly EmployerInternshipService _service;
    private readonly User _user;

    private readonly DataGridView _grid = new();
    private readonly TextBox _titleTextBox = new();
    private readonly TextBox _descriptionTextBox = new();
    private readonly TextBox _skillsTextBox = new();
    private readonly NumericUpDown _positionsInput = new();
    private readonly DateTimePicker _closingDatePicker = new();
    private readonly Label _messageLabel = new();

    private int? _selectedInternshipId;

    public EmployerInternshipManagementForm(EmployerInternshipService service, User user)
    {
        _service = service;
        _user = user;

        BuildInterface();
        ApplyTheme(this);

        Shown += async (_, _) => await LoadInternshipsAsync();
    }

    private void BuildInterface()
    {
        Text = "Employer | Manage Internships";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1100, 750);
        MinimumSize = new Size(950, 650);
        BackColor = Color.FromArgb(245, 247, 251);
        Font = new Font("Segoe UI", 9);

        Label heading = new()
        {
            Text = "Manage Internships",
            Location = new Point(25, 20),
            AutoSize = true,
            Font = new Font("Segoe UI", 19, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 43, 67)
        };

        Controls.Add(heading);

        GroupBox detailsGroup = new()
        {
            Text = "Internship Details",
            Location = new Point(25, 70),
            Size = new Size(1020, 250),
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };

        AddField(detailsGroup, "Title", _titleTextBox, 20, 35, 450, 30);
        AddField(detailsGroup, "Description", _descriptionTextBox, 20, 95, 450, 55);

        _descriptionTextBox.Multiline = true;
        _descriptionTextBox.ScrollBars = ScrollBars.Vertical;

        AddField(detailsGroup, "Required Skills", _skillsTextBox, 520, 35, 450, 30);

        Label positionsLabel = new()
        {
            Text = "Available Positions",
            Location = new Point(520, 95),
            AutoSize = true
        };

        _positionsInput.Location = new Point(520, 115);
        _positionsInput.Size = new Size(450, 30);
        _positionsInput.Minimum = 1;
        _positionsInput.Maximum = 1000;
        _positionsInput.Value = 1;

        Label closingLabel = new()
        {
            Text = "Closing Date",
            Location = new Point(20, 165),
            AutoSize = true
        };

        _closingDatePicker.Location = new Point(20, 185);
        _closingDatePicker.Size = new Size(450, 30);
        _closingDatePicker.Format = DateTimePickerFormat.Short;
        _closingDatePicker.MinDate = DateTime.Today;

        detailsGroup.Controls.Add(positionsLabel);
        detailsGroup.Controls.Add(_positionsInput);
        detailsGroup.Controls.Add(closingLabel);
        detailsGroup.Controls.Add(_closingDatePicker);

        Controls.Add(detailsGroup);

        Button addButton = CreateButton("Add Internship", 25, 335);
        Button updateButton = CreateButton("Update Internship", 185, 335);
        Button deleteButton = CreateButton("Delete Internship", 345, 335);
        Button clearButton = CreateButton("Clear Fields", 505, 335);

        addButton.Click += async (_, _) => await AddInternshipAsync();
        updateButton.Click += async (_, _) => await UpdateInternshipAsync();
        deleteButton.Click += async (_, _) => await DeleteInternshipAsync();
        clearButton.Click += (_, _) => ClearFields();

        Controls.AddRange(new Control[] { addButton, updateButton, deleteButton, clearButton });

        _messageLabel.Location = new Point(25, 395);
        _messageLabel.Size = new Size(1000, 30);
        _messageLabel.ForeColor = Color.DarkGreen;

        Controls.Add(_messageLabel);

        _grid.Location = new Point(25, 435);
        _grid.Size = new Size(1020, 250);
        _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = Color.White;

        _grid.SelectionChanged += Grid_SelectionChanged;

        Controls.Add(_grid);
    }

    private void AddField(Control parent, string labelText, TextBox textBox, int x, int y, int width, int height)
    {
        Label label = new()
        {
            Text = labelText,
            Location = new Point(x, y),
            AutoSize = true
        };

        textBox.Location = new Point(x, y + 20);
        textBox.Size = new Size(width, height);

        parent.Controls.Add(label);
        parent.Controls.Add(textBox);
    }

    private Button CreateButton(string text, int x, int y)
    {
        return new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(145, 40),
            BackColor = Color.FromArgb(35, 85, 135),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
    }

    private async Task LoadInternshipsAsync()
    {
        try
        {
            var internships = await _service.GetMyInternshipsAsync(_user.Id);

            _grid.DataSource = internships
                .Select(i => new
                {
                    i.Id,
                    i.Title,
                    i.Description,
                    i.RequiredSkills,
                    i.AvailablePositions,
                    ClosingDate = i.ClosingDate.ToShortDateString(),
                    ApprovalStatus = i.IsApproved ? "Approved" : "Pending",
                    Status = i.IsActive ? "Active" : "Inactive"
                })
                .ToList();

            _grid.ClearSelection();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private async Task AddInternshipAsync()
    {
        try
        {
            await _service.CreateInternshipAsync(
                _user.Id,
                _titleTextBox.Text,
                _descriptionTextBox.Text,
                _skillsTextBox.Text,
                (int)_positionsInput.Value,
                _closingDatePicker.Value.Date);

            ShowSuccess("Internship added successfully. Awaiting approval.");

            ClearFields();
            await LoadInternshipsAsync();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private async Task UpdateInternshipAsync()
    {
        if (_selectedInternshipId == null)
        {
            ShowError("Please select an internship first.");
            return;
        }

        try
        {
            await _service.UpdateInternshipAsync(
                _user.Id,
                _selectedInternshipId.Value,
                _titleTextBox.Text,
                _descriptionTextBox.Text,
                _skillsTextBox.Text,
                (int)_positionsInput.Value,
                _closingDatePicker.Value.Date);

            ShowSuccess("Internship updated. It now requires approval again.");

            ClearFields();
            await LoadInternshipsAsync();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private async Task DeleteInternshipAsync()
    {
        if (_selectedInternshipId == null)
        {
            ShowError("Please select an internship first.");
            return;
        }

        var result = MessageBox.Show(
            "Are you sure you want to delete this internship?",
            "Confirm Delete",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (result != DialogResult.Yes)
            return;

        try
        {
            await _service.DeleteInternshipAsync(_user.Id, _selectedInternshipId.Value);

            ShowSuccess("Internship deleted successfully.");

            ClearFields();
            await LoadInternshipsAsync();
        }
        catch (Exception ex)
        {
            ShowError(ex.Message);
        }
    }

    private void Grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (_grid.SelectedRows.Count == 0)
            return;

        var row = _grid.SelectedRows[0];

        _selectedInternshipId = Convert.ToInt32(row.Cells["Id"].Value);

        _titleTextBox.Text = Convert.ToString(row.Cells["Title"].Value) ?? "";
        _descriptionTextBox.Text = Convert.ToString(row.Cells["Description"].Value) ?? "";
        _skillsTextBox.Text = Convert.ToString(row.Cells["RequiredSkills"].Value) ?? "";
        _positionsInput.Value = Convert.ToDecimal(row.Cells["AvailablePositions"].Value);

        if (DateTime.TryParse(Convert.ToString(row.Cells["ClosingDate"].Value), out DateTime closingDate))
        {
            _closingDatePicker.Value = closingDate < DateTime.Today ? DateTime.Today : closingDate;
        }
    }

    private void ClearFields()
    {
        _selectedInternshipId = null;

        _titleTextBox.Clear();
        _descriptionTextBox.Clear();
        _skillsTextBox.Clear();

        _positionsInput.Value = 1;
        _closingDatePicker.Value = DateTime.Today;

        _grid.ClearSelection();
    }

    private void ShowSuccess(string message)
    {
        _messageLabel.ForeColor = Color.DarkGreen;
        _messageLabel.Text = message;
    }

    private void ShowError(string message)
    {
        _messageLabel.ForeColor = Color.DarkRed;
        _messageLabel.Text = message;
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
