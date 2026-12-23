using System.Collections.Generic;
using System.Linq;
using System;
using System.Drawing;
using System.Windows.Forms;
using InternshipTracker.Business.Services;
using InternshipTracker.Domain.Entities;

namespace InternshipTracker.UI.Forms;

public class CompanyProfileForm : Form
{
    private readonly CompanyProfileService _service;
    private readonly User _user;

    private TextBox _companyNameTextBox = new();
    private TextBox _descriptionTextBox = new();
    private TextBox _addressTextBox = new();
    private TextBox _contactEmailTextBox = new();

    private Label _approvalLabel = new();
    private Label _messageLabel = new();

    private Button _saveButton = new();

    public CompanyProfileForm(CompanyProfileService service, User user)
    {
        _service = service;
        _user = user;

        BuildInterface();
        ApplyTheme(this);

        Shown += async (_, _) => await LoadCompanyProfileAsync();
    }

    private void BuildInterface()
    {
        Text = "Employer | Company Profile";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(850, 700);
        MinimumSize = new Size(750, 650);
        BackColor = Color.FromArgb(245, 247, 251);
        Font = new Font("Segoe UI", 10);

        Label heading = new Label
        {
            Text = "Company Profile",
            Font = new Font("Segoe UI", 23, FontStyle.Bold),
            ForeColor = Color.FromArgb(25, 43, 67),
            Location = new Point(35, 25),
            AutoSize = true
        };

        Label subtitle = new Label
        {
            Text = "View and update your company's information.",
            Location = new Point(38, 75),
            AutoSize = true,
            ForeColor = Color.Gray
        };

        int labelX = 45;
        int inputX = 230;
        int inputWidth = 540;

        Controls.Add(heading);
        Controls.Add(subtitle);

        AddFieldLabel("Company Name", labelX, 135);
        _companyNameTextBox = CreateTextBox(inputX, 130, inputWidth, 35);
        Controls.Add(_companyNameTextBox);

        AddFieldLabel("Description", labelX, 200);
        _descriptionTextBox = CreateTextBox(inputX, 195, inputWidth, 100);
        _descriptionTextBox.Multiline = true;
        _descriptionTextBox.ScrollBars = ScrollBars.Vertical;
        Controls.Add(_descriptionTextBox);

        AddFieldLabel("Address", labelX, 325);
        _addressTextBox = CreateTextBox(inputX, 320, inputWidth, 60);
        _addressTextBox.Multiline = true;
        Controls.Add(_addressTextBox);

        AddFieldLabel("Contact Email", labelX, 410);
        _contactEmailTextBox = CreateTextBox(inputX, 405, inputWidth, 35);
        Controls.Add(_contactEmailTextBox);

        AddFieldLabel("Approval Status", labelX, 475);

        _approvalLabel = new Label
        {
            Location = new Point(inputX, 470),
            Size = new Size(inputWidth, 35),
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = Color.DarkBlue,
            Text = "Loading..."
        };

        Controls.Add(_approvalLabel);

        _saveButton = new Button
        {
            Text = "SAVE CHANGES",
            Location = new Point(inputX, 530),
            Size = new Size(180, 45),
            BackColor = Color.FromArgb(35, 100, 175),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };

        _saveButton.FlatAppearance.BorderSize = 0;
        _saveButton.Click += SaveButton_Click;

        Controls.Add(_saveButton);

        _messageLabel = new Label
        {
            Location = new Point(inputX, 585),
            Size = new Size(inputWidth, 40),
            ForeColor = Color.Firebrick,
            Font = new Font("Segoe UI", 9),
            AutoSize = false
        };

        Controls.Add(_messageLabel);
    }

    private void AddFieldLabel(string text, int x, int y)
    {
        Controls.Add(new Label
        {
            Text = text,
            Location = new Point(x, y),
            AutoSize = true,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = Color.FromArgb(55, 70, 90)
        });
    }

    private TextBox CreateTextBox(int x, int y, int width, int height)
    {
        return new TextBox
        {
            Location = new Point(x, y),
            Size = new Size(width, height),
            Font = new Font("Segoe UI", 10),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(35, 45, 60),
            BorderStyle = BorderStyle.FixedSingle
        };
    }

    private async Task LoadCompanyProfileAsync()
    {
        try
        {
            _saveButton.Enabled = false;

            Company? company = await _service.GetCompanyProfileAsync(_user.Id);

            if (company == null)
            {
                _messageLabel.Text = "No company profile found for this employer.";
                return;
            }

            _companyNameTextBox.Text = company.CompanyName;
            _descriptionTextBox.Text = company.Description;
            _addressTextBox.Text = company.Address;
            _contactEmailTextBox.Text = company.ContactEmail;

            _approvalLabel.Text = company.IsApproved ? "Approved" : "Pending Approval";
            _approvalLabel.ForeColor = company.IsApproved ? Color.ForestGreen : Color.DarkOrange;

            _messageLabel.Text = string.Empty;
        }
        catch (Exception ex)
        {
            _messageLabel.Text = "Could not load company profile: " + ex.Message;
        }
        finally
        {
            _saveButton.Enabled = true;
        }
    }

    private async void SaveButton_Click(object? sender, EventArgs e)
    {
        try
        {
            _saveButton.Enabled = false;
            _messageLabel.ForeColor = Color.DarkBlue;
            _messageLabel.Text = "Saving changes...";

            await _service.UpdateCompanyProfileAsync(
                _user.Id,
                _companyNameTextBox.Text,
                _descriptionTextBox.Text,
                _addressTextBox.Text,
                _contactEmailTextBox.Text);

            _messageLabel.ForeColor = Color.ForestGreen;
            _messageLabel.Text = "Company profile updated successfully.";

            await LoadCompanyProfileAsync();
        }
        catch (InvalidOperationException ex)
        {
            _messageLabel.ForeColor = Color.Firebrick;
            _messageLabel.Text = ex.Message;
        }
        catch (Exception)
        {
            _messageLabel.ForeColor = Color.Firebrick;
            _messageLabel.Text = "Unable to save company profile. Please try again.";
        }
        finally
        {
            _saveButton.Enabled = true;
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
