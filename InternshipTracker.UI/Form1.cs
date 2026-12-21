
using System;
using System.Drawing;
using System.Windows.Forms;
using InternshipTracker.UI.Services;

namespace InternshipTracker.UI;

public partial class Form1 : Form
{
    private readonly NotificationClient _notificationClient = new();
    private readonly TextBox _notificationBox = new();
    private readonly Label _connectionStatus = new();

    public Form1()
    {
        InitializeComponent();

        Text = "Internship Application Tracker";
        Size = new Size(800, 500);

        _connectionStatus.Text = "Connecting to notification server...";
        _connectionStatus.Location = new Point(20, 20);
        _connectionStatus.AutoSize = true;

        _notificationBox.Location = new Point(20, 60);
        _notificationBox.Size = new Size(730, 350);
        _notificationBox.Multiline = true;
        _notificationBox.ReadOnly = true;
        _notificationBox.ScrollBars = ScrollBars.Vertical;

        Controls.Add(_connectionStatus);
        Controls.Add(_notificationBox);

        _notificationClient.NotificationReceived += DisplayNotification;

        Load += Form1_Load;
        FormClosing += Form1_FormClosing;
    }

    private async void Form1_Load(object? sender, EventArgs e)
    {
        try
        {
            await _notificationClient.ConnectAsync();

            _connectionStatus.Text = "Connected to notification server.";
        }
        catch (Exception ex)
        {
            _connectionStatus.Text = "Connection failed: " + ex.Message;
        }
    }

    private void DisplayNotification(string message)
    {
        if (IsDisposed || !IsHandleCreated)
            return;

        BeginInvoke(() =>
        {
            _notificationBox.AppendText(
                message + Environment.NewLine + Environment.NewLine);
        });
    }

    private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _notificationClient.Disconnect();
    }
}
