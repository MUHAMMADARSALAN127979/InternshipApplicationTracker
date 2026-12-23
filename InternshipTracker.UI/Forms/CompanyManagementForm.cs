using System.Collections.Generic;
using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using InternshipTracker.Data.Context;
using InternshipTracker.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace InternshipTracker.UI.Forms;

public class CompanyManagementForm : Form
{
    private readonly ApplicationDbContext _dbContext;

    private readonly DataGridView _grid = new();
    private readonly TextBox _name = new();
    private readonly TextBox _description = new();
    private readonly TextBox _address = new();
    private readonly TextBox _email = new();

    public CompanyManagementForm(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;

        BuildInterface();
        ApplyTheme(this);

        Load += async (_, _) => await LoadCompaniesAsync();
    }

    private void BuildInterface()
    {
        Text = "Internship Tracker | Manage Companies";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(1100, 700);
        MinimumSize = new Size(900, 600);
        BackColor = Color.FromArgb(245, 247, 251);
        Font = new Font("Segoe UI", 10);

        Label heading = new Label
        {
            Text = "Company Management",
            Location = new Point(25, 20),
            AutoSize = true,
            Font = new Font("Segoe UI", 21, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 43, 67)
        };

        Panel inputPanel = new Panel
        {
            Location = new Point(25, 75),
            Size = new Size(1020, 150),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        AddInput(inputPanel, "Company Name", _name, 15, 15);
        AddInput(inputPanel, "Description", _description, 265, 15);
        AddInput(inputPanel, "Address", _address, 515, 15);
        AddInput(inputPanel, "Contact Email", _email, 765, 15);

        Button addButton = CreateButton("ADD COMPANY", 15, 90, Color.FromArgb(35, 100, 175));
        Button approveButton = CreateButton("APPROVE COMPANY", 175, 90, Color.FromArgb(35, 140, 90));
        Button rejectButton = CreateButton("REVOKE APPROVAL", 365, 90, Color.FromArgb(180, 55, 55));
        Button refreshButton = CreateButton("REFRESH", 555, 90, Color.FromArgb(85, 100, 120));
        Button deleteButton = CreateButton("DELETE COMPANY", 745, 90, Color.FromArgb(150, 35, 35));

        addButton.Click += async (_, _) => await AddCompanyAsync();
        approveButton.Click += async (_, _) => await SetApprovalAsync(true);
        rejectButton.Click += async (_, _) => await SetApprovalAsync(false);
        refreshButton.Click += async (_, _) => await LoadCompaniesAsync();
        deleteButton.Click += async (_, _) => await DeleteCompanyAsync();

        inputPanel.Controls.AddRange(new Control[]
        {
            addButton,
            approveButton,
            rejectButton,
            refreshButton,
            deleteButton
        });

        _grid.Location = new Point(25, 245);
        _grid.Size = new Size(1020, 390);
        _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.MultiSelect = false;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = Color.White;
        _grid.RowHeadersVisible = false;

        _grid.Columns.Add("Id", "ID");
        _grid.Columns.Add("CompanyName", "Company Name");
        _grid.Columns.Add("Description", "Description");
        _grid.Columns.Add("Address", "Address");
        _grid.Columns.Add("ContactEmail", "Contact Email");
        _grid.Columns.Add("IsApproved", "Approval Status");

        Controls.Add(heading);
        Controls.Add(inputPanel);
        Controls.Add(_grid);
    }

    private void AddInput(Panel panel, string labelText, TextBox textBox, int x, int y)
    {
        Label label = new Label
        {
            Text = labelText,
            Location = new Point(x, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 9, FontStyle.Bold)
        };

        textBox.Location = new Point(x, y + 25);
        textBox.Size = new Size(225, 30);
        textBox.Font = new Font("Segoe UI", 9);

        panel.Controls.Add(label);
        panel.Controls.Add(textBox);
    }

    private Button CreateButton(string text, int x, int y, Color color)
    {
        return new Button
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(150, 40),
            BackColor = color,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
    }

    private async Task LoadCompaniesAsync()
    {
        try
        {
            var companies = await _dbContext.Companies
                .AsNoTracking()
                .OrderBy(c => c.CompanyName)
                .ToListAsync();

            _grid.Rows.Clear();

            foreach (var company in companies)
            {
                _grid.Rows.Add(
                    company.Id,
                    company.CompanyName,
                    company.Description,
                    company.Address,
                    company.ContactEmail,
                    company.IsApproved ? "Approved" : "Pending");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not load companies: " + ex.Message, "Database Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task AddCompanyAsync()
    {
        if (string.IsNullOrWhiteSpace(_name.Text) ||
            string.IsNullOrWhiteSpace(_description.Text) ||
            string.IsNullOrWhiteSpace(_address.Text) ||
            string.IsNullOrWhiteSpace(_email.Text))
        {
            MessageBox.Show("Please complete all company fields.");
            return;
        }

        try
        {
            var company = new Company
            {
                CompanyName = _name.Text.Trim(),
                Description = _description.Text.Trim(),
                Address = _address.Text.Trim(),
                ContactEmail = _email.Text.Trim(),
                IsApproved = false
            };

            await _dbContext.Companies.AddAsync(company);
            await _dbContext.SaveChangesAsync();

            _name.Clear();
            _description.Clear();
            _address.Clear();
            _email.Clear();

            await LoadCompaniesAsync();

            MessageBox.Show("Company added successfully. It is pending approval.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not add company: " + ex.Message, "Database Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task SetApprovalAsync(bool approved)
    {
        if (_grid.SelectedRows.Count == 0)
        {
            MessageBox.Show("Please select a company first.");
            return;
        }

        int companyId = Convert.ToInt32(_grid.SelectedRows[0].Cells["Id"].Value);

        try
        {
            var company = await _dbContext.Companies.FirstOrDefaultAsync(c => c.Id == companyId);

            if (company == null)
            {
                MessageBox.Show("Company not found.");
                await LoadCompaniesAsync();
                return;
            }

            company.IsApproved = approved;
            company.UpdatedAt = DateTime.UtcNow;

            await _dbContext.SaveChangesAsync();
            await LoadCompaniesAsync();

            MessageBox.Show(
                approved ? "Company approved successfully." : "Company approval revoked.",
                "Company Management",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not update company: " + ex.Message, "Database Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task DeleteCompanyAsync()
    {
        if (_grid.SelectedRows.Count == 0)
        {
            MessageBox.Show("Please select a company first.");
            return;
        }

        int companyId = Convert.ToInt32(_grid.SelectedRows[0].Cells["Id"].Value);

        try
        {
            var company = await _dbContext.Companies
                .Include(c => c.Employers)
                .Include(c => c.Internships)
                .FirstOrDefaultAsync(c => c.Id == companyId);

            if (company == null)
            {
                MessageBox.Show("Company not found.");
                await LoadCompaniesAsync();
                return;
            }

            // Protect companies that have related records.
            if (company.Employers.Any() || company.Internships.Any())
            {
                MessageBox.Show(
                    "This company cannot be deleted because it has " +
                    "associated employers or internships.\n\n" +
                    "Existing project records must be preserved.",
                    "Deletion Not Allowed",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            DialogResult result = MessageBox.Show(
                "Are you sure you want to delete this company?\n\n" +
                "Company: " + company.CompanyName +
                "\n\nThis action cannot be undone.",
                "Confirm Company Deletion",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
                return;

            _dbContext.Companies.Remove(company);

            await _dbContext.SaveChangesAsync();

            await LoadCompaniesAsync();

            MessageBox.Show("Company deleted successfully.", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not delete company: " + ex.Message, "Database Error",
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
