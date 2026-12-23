using System.Collections.Generic;
using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using InternshipTracker.Data.Context;
using Microsoft.EntityFrameworkCore;

namespace InternshipTracker.UI.Forms;

public class InternshipManagementForm : Form
{
    private readonly ApplicationDbContext _dbContext;
    private readonly DataGridView _grid = new();

    public InternshipManagementForm(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;

        BuildInterface();
        ApplyTheme(this);
        Load += async (_, _) => await LoadInternshipsAsync();
    }

    private void BuildInterface()
    {
        Text = "Internship Management";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1150, 650);
        MinimumSize = new Size(950, 500);
        BackColor = Color.White;

        var heading = new Label
        {
            Text = "INTERNSHIP MANAGEMENT",
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            Location = new Point(20, 20),
            AutoSize = true
        };

        var description = new Label
        {
            Text = "Review, approve and manage internship postings.",
            Font = new Font("Segoe UI", 10),
            Location = new Point(22, 60),
            AutoSize = true,
            ForeColor = Color.DimGray
        };

        _grid.Location = new Point(20, 110);
        _grid.Size = new Size(1090, 400);
        _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AutoGenerateColumns = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = Color.White;

        AddColumn("Id", "ID", 45);
        AddColumn("Title", "Internship Title", 150);
        AddColumn("CompanyName", "Company", 130);
        AddColumn("AvailablePositions", "Positions", 65);
        AddColumn("ClosingDate", "Closing Date", 100);
        AddColumn("IsApproved", "Approved", 75);
        AddColumn("IsActive", "Active", 65);

        var approveButton = CreateButton("APPROVE", 20, Color.SeaGreen);
        var revokeButton = CreateButton("REVOKE APPROVAL", 165, Color.DarkOrange);
        var deactivateButton = CreateButton("DEACTIVATE", 310, Color.Firebrick);
        var activateButton = CreateButton("ACTIVATE", 455, Color.RoyalBlue);
        var refreshButton = CreateButton("REFRESH", 600, Color.DimGray);

        approveButton.Click += async (_, _) => await SetApprovalAsync(true);
        revokeButton.Click += async (_, _) => await SetApprovalAsync(false);
        deactivateButton.Click += async (_, _) => await SetActiveAsync(false);
        activateButton.Click += async (_, _) => await SetActiveAsync(true);
        refreshButton.Click += async (_, _) => await LoadInternshipsAsync();

        var buttonPanel = new Panel
        {
            Location = new Point(20, 530),
            Size = new Size(900, 45),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        buttonPanel.Controls.AddRange(new Control[]
        {
            approveButton,
            revokeButton,
            deactivateButton,
            activateButton,
            refreshButton
        });

        Controls.AddRange(new Control[] { heading, description, _grid, buttonPanel });
    }

    private void AddColumn(string property, string header, float fillWeight)
    {
        _grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = property,
            HeaderText = header,
            Name = property,
            FillWeight = fillWeight
        });
    }

    private Button CreateButton(string text, int x, Color color)
    {
        return new Button
        {
            Text = text,
            Location = new Point(x, 5),
            Size = new Size(135, 35),
            BackColor = color,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
    }

    private async Task LoadInternshipsAsync()
    {
        try
        {
            var internships = await _dbContext.Internships
                .AsNoTracking()
                .Include(i => i.Company)
                .OrderByDescending(i => i.CreatedAt)
                .Select(i => new
                {
                    i.Id,
                    i.Title,
                    CompanyName = i.Company.CompanyName,
                    i.AvailablePositions,
                    ClosingDate = i.ClosingDate.ToString("dd-MMM-yyyy"),
                    i.IsApproved,
                    i.IsActive
                })
                .ToListAsync();

            _grid.DataSource = internships;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Unable to load internships.\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private int? GetSelectedInternshipId()
    {
        if (_grid.CurrentRow == null)
        {
            MessageBox.Show("Please select an internship first.", "Selection Required",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);

            return null;
        }

        return Convert.ToInt32(_grid.CurrentRow.Cells["Id"].Value);
    }

    private async Task SetApprovalAsync(bool approved)
    {
        var internshipId = GetSelectedInternshipId();

        if (internshipId == null)
            return;

        try
        {
            var internship = await _dbContext.Internships
                .FirstOrDefaultAsync(i => i.Id == internshipId.Value);

            if (internship == null)
            {
                MessageBox.Show("Internship not found.");
                await LoadInternshipsAsync();
                return;
            }

            internship.IsApproved = approved;
            internship.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            MessageBox.Show(
                approved
                    ? "Internship approved successfully."
                    : "Internship approval revoked successfully.",
                "Success",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            await LoadInternshipsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Unable to update approval.\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task SetActiveAsync(bool active)
    {
        var internshipId = GetSelectedInternshipId();

        if (internshipId == null)
            return;

        try
        {
            var internship = await _dbContext.Internships
                .FirstOrDefaultAsync(i => i.Id == internshipId.Value);

            if (internship == null)
            {
                MessageBox.Show("Internship not found.");
                await LoadInternshipsAsync();
                return;
            }

            internship.IsActive = active;
            internship.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();

            MessageBox.Show(
                active
                    ? "Internship activated successfully."
                    : "Internship deactivated successfully.",
                "Success",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            await LoadInternshipsAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Unable to update internship status.\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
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
