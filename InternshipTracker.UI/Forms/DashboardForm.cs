
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using InternshipTracker.Business.Services;
using InternshipTracker.Data.Context;
using InternshipTracker.Domain.Entities;
using InternshipTracker.Domain.Enums;
using InternshipTracker.UI.Services;

namespace InternshipTracker.UI.Forms;

/// <summary>
/// Role-based dashboard with real-time notification support
/// for students, employers and placement officers.
/// </summary>
public class DashboardForm : Form
{
    private static readonly Color SidebarColor = Color.FromArgb(17, 34, 58);
    private static readonly Color SidebarHover = Color.FromArgb(30, 52, 84);
    private static readonly Color SidebarText = Color.FromArgb(205, 215, 230);
    private static readonly Color UserCardColor = Color.FromArgb(13, 27, 47);
    private static readonly Color Accent = Color.FromArgb(14, 138, 125);
    private static readonly Color AccentSoft = Color.FromArgb(224, 244, 241);
    private static readonly Color WorkspaceColor = Color.FromArgb(243, 245, 249);
    private static readonly Color CardBorder = Color.FromArgb(222, 228, 237);
    private static readonly Color InkColor = Color.FromArgb(27, 42, 65);
    private static readonly Color MutedColor = Color.FromArgb(107, 122, 144);

    private const string IconFont = "Segoe MDL2 Assets";

    private readonly User _user;
    private readonly ApplicationDbContext _dbContext;
    private readonly PlacementOfficerApplicationService _applicationService;
    private readonly InterviewService _interviewService;
    private readonly CompanyProfileService _companyProfileService;
    private readonly EmployerInternshipService _employerInternshipService;
    private readonly EmployerApplicationService _employerApplicationService;
    private readonly StudentInternshipService _studentInternshipService;
    private readonly StudentApplicationService _studentApplicationService;
    private readonly StudentProfileService _studentProfileService;

    private readonly string _notificationToken;
    private NotificationClient? _notificationClient;

    private bool _isLoggingOut;

    public DashboardForm(
        User user,
        ApplicationDbContext dbContext,
        PlacementOfficerApplicationService applicationService,
        InterviewService interviewService,
        CompanyProfileService companyProfileService,
        EmployerInternshipService employerInternshipService,
        EmployerApplicationService employerApplicationService,
        StudentInternshipService studentInternshipService,
        StudentApplicationService studentApplicationService,
        StudentProfileService studentProfileService,
        string notificationToken)
    {
        _user = user ?? throw new ArgumentNullException(nameof(user));
        _dbContext = dbContext;
        _applicationService = applicationService;
        _interviewService = interviewService;
        _companyProfileService = companyProfileService;
        _employerInternshipService = employerInternshipService;
        _employerApplicationService = employerApplicationService;
        _studentInternshipService = studentInternshipService;
        _studentApplicationService = studentApplicationService;
        _studentProfileService = studentProfileService;

        _notificationToken = notificationToken ?? string.Empty;

        BuildDashboard();

        _notificationClient = new NotificationClient();

        _notificationClient.NotificationReceived +=
            OnNotificationReceived;

        Shown += async (_, _) =>
            await ConnectNotificationClientAsync();

        FormClosed += (_, _) =>
        {
            if (_notificationClient != null)
            {
                _notificationClient.NotificationReceived -=
                    OnNotificationReceived;

                _notificationClient.Dispose();
                _notificationClient = null;
            }
        };
    }

    // =====================================================================
    // Logout
    // =====================================================================

    private void Logout()
    {
        if (_isLoggingOut)
            return;

        _isLoggingOut = true;

        // Close only the dashboard.
        // Form1 remains alive and becomes visible again.
        Close();
    }

    // =====================================================================
    // Notifications
    // =====================================================================

    private async Task ConnectNotificationClientAsync()
    {
        try
        {
            if (_notificationClient == null)
                return;

            if (string.IsNullOrWhiteSpace(_notificationToken))
            {
                System.Diagnostics.Debug.WriteLine(
                    "Notification connection skipped: token is missing.");

                return;
            }

            await _notificationClient.ConnectAsync(_notificationToken);

            System.Diagnostics.Debug.WriteLine(
                $"Notification client connected for user {_user.Id} " +
                $"with role {_user.Role}.");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Notification connection failed: {ex.Message}");
        }
    }

    private void OnNotificationReceived(string notification)
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke(new Action(() =>
                    OnNotificationReceived(notification)));
            }
            catch (InvalidOperationException)
            {
                // Dashboard is closing.
            }

            return;
        }

        if (DataChangeEvents.TryRead(
            notification,
            out string entityType,
            out int entityId))
        {
            DataChangeEvents.Publish(entityType, entityId);
            return;
        }

        try
        {
            using JsonDocument document =
                JsonDocument.Parse(notification);

            JsonElement root = document.RootElement;

            if (!root.TryGetProperty(
                "UserId", out JsonElement userIdElement))
                return;

            if (userIdElement.ValueKind != JsonValueKind.Number ||
                !userIdElement.TryGetInt32(out int notificationUserId))
                return;

            if (notificationUserId != _user.Id)
                return;

            string message = root.TryGetProperty(
                "Message", out JsonElement messageElement) &&
                messageElement.ValueKind == JsonValueKind.String
                    ? messageElement.GetString()
                        ?? "Application status updated."
                    : "Application status updated.";

            MessageBox.Show(
                this,
                message,
                "Application Notification",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (JsonException)
        {
            System.Diagnostics.Debug.WriteLine(
                "Invalid notification received.");
        }
        catch (InvalidOperationException)
        {
            System.Diagnostics.Debug.WriteLine(
                "Notification could not be processed.");
        }
    }

    // =====================================================================
    // DPI helpers
    // =====================================================================

    private static int S(Control control, int value)
    {
        return (int)Math.Round(value * control.DeviceDpi / 96.0);
    }

    private int S(int value) => S(this, value);

    // =====================================================================
    // UI construction
    // =====================================================================

    private void BuildDashboard()
    {
        Text = "Internship Tracker | Dashboard";
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        BackColor = WorkspaceColor;
        DoubleBuffered = true;

        Size = new Size(S(1200), S(760));
        MinimumSize = new Size(S(980), S(620));

        Panel workspace = BuildWorkspace();
        Panel sidebar = BuildSidebar();

        Controls.Add(workspace);
        Controls.Add(sidebar);
    }

    // ---------- Sidebar ----------

    private Panel BuildSidebar()
    {
        int sidebarWidth = S(270);
        int navPadding = S(14);

        Panel sidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = sidebarWidth,
            BackColor = SidebarColor
        };

        FlowLayoutPanel nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(navPadding, S(12), navPadding, 0),
            BackColor = SidebarColor,
            AutoScroll = false
        };

        foreach (DashboardItem item in GetDashboardItems())
        {
            NavButton button = new NavButton(
                item.Title,
                item.Glyph,
                SidebarText,
                SidebarHover,
                Accent)
            {
                Size = new Size(
                    sidebarWidth - navPadding * 2,
                    S(48)),
                Margin = new Padding(0, 0, 0, S(4))
            };

            button.Click += (_, _) =>
                HandleDashboardAction(item.Title);

            nav.Controls.Add(button);
        }

        NavButton logout = new NavButton(
            "Log out",
            "\uE7E8",
            Color.FromArgb(240, 170, 170),
            Color.FromArgb(70, 38, 48),
            Color.FromArgb(120, 52, 66))
        {
            Dock = DockStyle.Bottom,
            Height = S(54)
        };

        // Updated logout action.
        logout.Click += (_, _) => Logout();

        Panel userCard = BuildUserCard();
        Panel brand = BuildBrand();

        sidebar.Controls.Add(nav);
        sidebar.Controls.Add(userCard);
        sidebar.Controls.Add(logout);
        sidebar.Controls.Add(brand);

        return sidebar;
    }

    private Panel BuildBrand()
    {
        Panel brand = new Panel
        {
            Dock = DockStyle.Top,
            Height = S(100),
            BackColor = SidebarColor
        };

        Panel tile = new Panel
        {
            Size = new Size(S(40), S(40)),
            BackColor = SidebarColor
        };

        tile.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle r = new Rectangle(
                0, 0, tile.Width - 1, tile.Height - 1);

            using GraphicsPath path = RoundedRect(r, S(9));
            using SolidBrush fill = new SolidBrush(Accent);

            e.Graphics.FillPath(fill, path);

            using Font tileFont = new Font(
                "Segoe UI", 11, FontStyle.Bold);

            TextRenderer.DrawText(
                e.Graphics,
                "IT",
                tileFont,
                r,
                Color.White,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding);
        };

        FlowLayoutPanel text = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = SidebarColor,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        Label name = new Label
        {
            Text = "Internship Tracker",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 12),
            ForeColor = Color.White,
            Margin = Padding.Empty
        };

        Label tagline = new Label
        {
            Text = "Placement portal",
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(140, 160, 188),
            Margin = new Padding(S(1), 0, 0, 0)
        };

        text.Controls.Add(name);
        text.Controls.Add(tagline);

        brand.Controls.Add(tile);
        brand.Controls.Add(text);

        brand.Layout += (_, _) =>
        {
            tile.Location = new Point(
                S(22),
                (brand.Height - tile.Height) / 2);

            text.Location = new Point(
                tile.Right + S(12),
                (brand.Height - text.Height) / 2);
        };

        return brand;
    }

    private Panel BuildUserCard()
    {
        Panel card = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = S(88),
            BackColor = UserCardColor
        };

        Panel avatar = new Panel
        {
            Size = new Size(S(44), S(44)),
            BackColor = UserCardColor
        };

        avatar.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using SolidBrush fill = new SolidBrush(Accent);

            e.Graphics.FillEllipse(
                fill, 0, 0, avatar.Width - 1, avatar.Height - 1);

            using Font initialsFont = new Font(
                "Segoe UI", 11, FontStyle.Bold);

            TextRenderer.DrawText(
                e.Graphics,
                GetInitials(),
                initialsFont,
                new Rectangle(0, 0, avatar.Width, avatar.Height),
                Color.White,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding);
        };

        Font nameFont = new Font("Segoe UI Semibold", 10);
        Font roleFont = new Font("Segoe UI", 8.5f);

        int textWidth =
            S(270) - S(20) - S(44) - S(12) - S(14);

        FlowLayoutPanel text = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = UserCardColor,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };

        Label name = new Label
        {
            Text = _user.FullName,
            AutoSize = false,
            AutoEllipsis = true,
            Size = new Size(textWidth, nameFont.Height + S(4)),
            Font = nameFont,
            ForeColor = Color.White,
            Margin = Padding.Empty
        };

        Label role = new Label
        {
            Text = GetRoleDisplayName(),
            AutoSize = false,
            AutoEllipsis = true,
            Size = new Size(textWidth, roleFont.Height + S(2)),
            Font = roleFont,
            ForeColor = Color.FromArgb(120, 205, 195),
            Margin = Padding.Empty
        };

        text.Controls.Add(name);
        text.Controls.Add(role);

        card.Controls.Add(avatar);
        card.Controls.Add(text);

        card.Layout += (_, _) =>
        {
            avatar.Location = new Point(
                S(20),
                (card.Height - avatar.Height) / 2);

            text.Location = new Point(
                avatar.Right + S(12),
                (card.Height - text.Height) / 2);
        };

        return card;
    }

    // ---------- Workspace ----------

    private Panel BuildWorkspace()
    {
        Panel workspace = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = WorkspaceColor
        };

        FlowLayoutPanel cards = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = true,
            Padding = new Padding(S(40), S(8), S(20), S(20)),
            BackColor = WorkspaceColor
        };

        foreach (DashboardItem item in GetDashboardItems())
        {
            ActionCard card = new ActionCard(
                item.Title,
                item.Description,
                item.Glyph)
            {
                Size = new Size(S(390), S(132)),
                Margin = new Padding(0, 0, S(22), S(22))
            };

            card.Click += (_, _) =>
                HandleDashboardAction(item.Title);

            cards.Controls.Add(card);
        }

        FlowLayoutPanel header = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(S(40), S(30), S(20), S(14)),
            BackColor = WorkspaceColor
        };

        Label greeting = new Label
        {
            Text = GetGreeting() + ", " + FirstName(),
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 22),
            ForeColor = InkColor,
            Margin = new Padding(0, 0, 0, S(2))
        };

        Label date = new Label
        {
            Text = DateTime.Now.ToString("dddd, d MMMM yyyy"),
            AutoSize = true,
            Font = new Font("Segoe UI", 10),
            ForeColor = MutedColor,
            Margin = new Padding(S(3), 0, 0, S(22))
        };

        Label section = new Label
        {
            Text = GetSectionHeading(),
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 12),
            ForeColor = InkColor,
            Margin = new Padding(S(3), 0, 0, 0)
        };

        header.Controls.Add(greeting);
        header.Controls.Add(date);
        header.Controls.Add(section);

        workspace.Controls.Add(cards);
        workspace.Controls.Add(header);

        return workspace;
    }

    // =====================================================================
    // Navigation
    // =====================================================================

    private void HandleDashboardAction(string item)
    {
        if (_user.Role == UserRole.Student &&
            item == "View Available Internships")
        {
            using var form = new StudentAvailableInternshipsForm(
                _studentInternshipService,
                _studentApplicationService,
                _user.Id);

            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.Student &&
            item == "My Applications")
        {
            using var form = new StudentMyApplicationsForm(
                _studentApplicationService,
                _user.Id);

            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.Student &&
            item == "Application Status")
        {
            using var form = new StudentApplicationStatusForm(
                _studentApplicationService,
                _user.Id);

            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.Student &&
            item == "My Profile")
        {
            using var form = new StudentProfileForm(
                _studentProfileService,
                _user.Id);

            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.PlacementOfficer &&
            item == "Manage Companies")
        {
            using var form = new CompanyManagementForm(_dbContext);
            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.PlacementOfficer &&
            item == "Approve Internships")
        {
            using var form = new InternshipManagementForm(_dbContext);
            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.PlacementOfficer &&
            item == "Manage Applications")
        {
            using var form = new ApplicationManagementForm(
                _applicationService,
                _user);

            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.PlacementOfficer &&
            item == "Schedule Interviews")
        {
            using var form = new ScheduleInterviewForm(
                _interviewService,
                _user);

            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.Employer &&
            item == "Company Profile")
        {
            using var form = new CompanyProfileForm(
                _companyProfileService,
                _user);

            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.Employer &&
            item == "Manage Internships")
        {
            using var form = new EmployerInternshipManagementForm(
                _employerInternshipService,
                _user);

            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.Employer &&
            item == "View Applications")
        {
            using var form = new EmployerApplicationManagementForm(
                _employerApplicationService,
                _user);

            form.ShowDialog(this);
            return;
        }

        if (_user.Role == UserRole.Employer &&
            item == "Review Candidates")
        {
            using var form = new EmployerReviewCandidatesForm(
                _employerApplicationService,
                _user);

            form.ShowDialog(this);
            return;
        }

        MessageBox.Show(
            item + " functionality will be connected next.",
            "Dashboard",
            MessageBoxButtons.OK,
            MessageBoxIcon.Information);
    }

    // =====================================================================
    // Role content
    // =====================================================================

    private string GetRoleDisplayName()
    {
        return _user.Role switch
        {
            UserRole.Student => "Student",
            UserRole.Employer => "Employer",
            UserRole.PlacementOfficer => "Placement officer",
            _ => _user.Role.ToString()
        };
    }

    private string GetSectionHeading()
    {
        return _user.Role switch
        {
            UserRole.Student =>
                "Find internships and follow your applications",

            UserRole.Employer =>
                "Manage your postings and review applicants",

            UserRole.PlacementOfficer =>
                "Approve companies and monitor placements",

            _ => "Dashboard"
        };
    }

    private DashboardItem[] GetDashboardItems()
    {
        return _user.Role switch
        {
            UserRole.Student => new[]
            {
                new DashboardItem(
                    "View Available Internships",
                    "Search and apply to approved openings.",
                    "\uE721"),

                new DashboardItem(
                    "My Applications",
                    "See everything you have applied to.",
                    "\uE8A5"),

                new DashboardItem(
                    "Application Status",
                    "Track progress, interviews and decisions.",
                    "\uE81C"),

                new DashboardItem(
                    "My Profile",
                    "Update your details, skills and CV.",
                    "\uE77B")
            },

            UserRole.Employer => new[]
            {
                new DashboardItem(
                    "Manage Internships",
                    "Create and edit your internship postings.",
                    "\uE70F"),

                new DashboardItem(
                    "View Applications",
                    "Browse applications to your postings.",
                    "\uE8A5"),

                new DashboardItem(
                    "Review Candidates",
                    "Update statuses and record decisions.",
                    "\uE716"),

                new DashboardItem(
                    "Company Profile",
                    "Keep your company details up to date.",
                    "\uE80F")
            },

            UserRole.PlacementOfficer => new[]
            {
                new DashboardItem(
                    "Manage Companies",
                    "Approve or reject company registrations.",
                    "\uE716"),

                new DashboardItem(
                    "Approve Internships",
                    "Review postings before they go live.",
                    "\uE73E"),

                new DashboardItem(
                    "Manage Applications",
                    "Monitor applications across all postings.",
                    "\uE8A5"),

                new DashboardItem(
                    "Schedule Interviews",
                    "Set the date, time and location.",
                    "\uE787")
            },

            _ => Array.Empty<DashboardItem>()
        };
    }

    // =====================================================================
    // Helpers
    // =====================================================================

    private static string GetGreeting()
    {
        int hour = DateTime.Now.Hour;

        if (hour < 12) return "Good morning";
        if (hour < 18) return "Good afternoon";

        return "Good evening";
    }

    private string FirstName()
    {
        string full = (_user.FullName ?? string.Empty).Trim();

        int space = full.IndexOf(' ');

        return space > 0
            ? full.Substring(0, space)
            : full;
    }

    private string GetInitials()
    {
        string[] parts = (_user.FullName ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length == 0)
            return "?";

        if (parts.Length == 1)
            return parts[0].Substring(0, 1).ToUpper();

        return (
            parts[0].Substring(0, 1) +
            parts[^1].Substring(0, 1)).ToUpper();
    }

    private static GraphicsPath RoundedRect(
        Rectangle bounds,
        int radius)
    {
        int d = Math.Max(2, radius * 2);

        GraphicsPath path = new GraphicsPath();

        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(
            bounds.Right - d,
            bounds.Bottom - d,
            d, d, 0, 90);

        path.AddArc(
            bounds.X,
            bounds.Bottom - d,
            d, d, 90, 90);

        path.CloseFigure();

        return path;
    }

    // =====================================================================
    // Supporting types
    // =====================================================================

    private sealed record DashboardItem(
        string Title,
        string Description,
        string Glyph);

    private sealed class NavButton : Control
    {
        private readonly string _label;
        private readonly string _glyph;
        private readonly Color _textColor;
        private readonly Color _hoverColor;
        private readonly Color _pressColor;

        private readonly Font _labelFont =
            new Font("Segoe UI", 10);

        private readonly Font _glyphFont =
            new Font(IconFont, 12);

        private bool _hovered;
        private bool _pressed;

        public NavButton(
            string label,
            string glyph,
            Color textColor,
            Color hoverColor,
            Color pressColor)
        {
            _label = label;
            _glyph = glyph;
            _textColor = textColor;
            _hoverColor = hoverColor;
            _pressColor = pressColor;

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.StandardClick,
                true);

            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = SidebarColor;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _labelFont.Dispose();
                _glyphFont.Dispose();
            }

            base.Dispose(disposing);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            _pressed = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            _pressed = true;
            Invalidate();
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _pressed = false;
            Invalidate();
            base.OnMouseUp(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Enter ||
                   keyData == Keys.Space ||
                   base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter ||
                e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SidebarColor);

            Color fillColor = _pressed
                ? _pressColor
                : (_hovered || Focused)
                    ? _hoverColor
                    : SidebarColor;

            Rectangle body = new Rectangle(
                0, 0, Width - 1, Height - 1);

            if (fillColor != SidebarColor)
            {
                using GraphicsPath path =
                    RoundedRect(body, S(this, 8));

                using SolidBrush fill =
                    new SolidBrush(fillColor);

                g.FillPath(fill, path);
            }

            int iconWidth = S(this, 36);

            Rectangle iconRect = new Rectangle(
                S(this, 10), 0, iconWidth, Height);

            TextRenderer.DrawText(
                g,
                _glyph,
                _glyphFont,
                iconRect,
                _textColor,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding);

            Rectangle textRect = new Rectangle(
                iconRect.Right + S(this, 6),
                0,
                Width - iconRect.Right - S(this, 14),
                Height);

            TextRenderer.DrawText(
                g,
                _label,
                _labelFont,
                textRect,
                _textColor,
                TextFormatFlags.Left |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPadding);
        }
    }

    private sealed class ActionCard : Control
    {
        private readonly string _title;
        private readonly string _description;
        private readonly string _glyph;

        private readonly Font _titleFont =
            new Font("Segoe UI Semibold", 11.5f);

        private readonly Font _descFont =
            new Font("Segoe UI", 9.5f);

        private readonly Font _iconFont =
            new Font(IconFont, 20);

        private readonly Font _chevronFont =
            new Font(IconFont, 10);

        private bool _hovered;

        public ActionCard(
            string title,
            string description,
            string glyph)
        {
            _title = title;
            _description = description;
            _glyph = glyph;

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.StandardClick,
                true);

            TabStop = true;
            Cursor = Cursors.Hand;
            BackColor = WorkspaceColor;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _titleFont.Dispose();
                _descFont.Dispose();
                _iconFont.Dispose();
                _chevronFont.Dispose();
            }

            base.Dispose(disposing);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hovered = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hovered = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        protected override void OnLostFocus(EventArgs e)
        {
            Invalidate();
            base.OnLostFocus(e);
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return keyData == Keys.Enter ||
                   keyData == Keys.Space ||
                   base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter ||
                e.KeyCode == Keys.Space)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(WorkspaceColor);

            bool highlight = _hovered || Focused;

            Rectangle body = new Rectangle(
                0, 0, Width - 1, Height - 1);

            using (GraphicsPath path =
                RoundedRect(body, S(this, 12)))
            using (SolidBrush fill = new SolidBrush(Color.White))
            using (Pen border = new Pen(
                highlight ? Accent : CardBorder,
                highlight ? 1.6f : 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(border, path);
            }

            int tileSize = S(this, 56);

            Rectangle tile = new Rectangle(
                S(this, 22),
                (Height - tileSize) / 2,
                tileSize,
                tileSize);

            using (GraphicsPath tilePath =
                RoundedRect(tile, S(this, 12)))
            using (SolidBrush tileFill =
                new SolidBrush(highlight ? Accent : AccentSoft))
            {
                g.FillPath(tileFill, tilePath);
            }

            TextRenderer.DrawText(
                g,
                _glyph,
                _iconFont,
                tile,
                highlight ? Color.White : Accent,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding);

            int textX = tile.Right + S(this, 16);
            int chevronWidth = S(this, 40);

            int textWidth = Math.Max(
                S(this, 60),
                Width - textX - chevronWidth);

            TextFormatFlags titleFlags =
                TextFormatFlags.Left |
                TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis |
                TextFormatFlags.NoPadding;

            TextFormatFlags descFlags =
                TextFormatFlags.Left |
                TextFormatFlags.WordBreak |
                TextFormatFlags.NoPadding;

            int titleHeight = _titleFont.Height;

            int descHeight = TextRenderer.MeasureText(
                g,
                _description,
                _descFont,
                new Size(textWidth, int.MaxValue),
                descFlags).Height;

            int gap = S(this, 4);

            int totalHeight = titleHeight + gap + descHeight;

            int top = Math.Max(
                S(this, 6),
                (Height - totalHeight) / 2);

            TextRenderer.DrawText(
                g,
                _title,
                _titleFont,
                new Rectangle(
                    textX, top, textWidth, titleHeight),
                InkColor,
                titleFlags);

            TextRenderer.DrawText(
                g,
                _description,
                _descFont,
                new Rectangle(
                    textX,
                    top + titleHeight + gap,
                    textWidth,
                    descHeight),
                MutedColor,
                descFlags);

            TextRenderer.DrawText(
                g,
                "\uE76C",
                _chevronFont,
                new Rectangle(
                    Width - chevronWidth,
                    0,
                    chevronWidth - S(this, 8),
                    Height),
                highlight
                    ? Accent
                    : Color.FromArgb(170, 180, 196),
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter |
                TextFormatFlags.NoPadding);
        }
    }
}
