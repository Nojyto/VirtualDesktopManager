namespace VirtualDesktopManager.Managers;

public class TrayIconManager(ILogger<TrayIconManager> logger, IHostApplicationLifetime applicationLifetime) : IDisposable
{
    private NotifyIcon? _notifyIcon;

    public void Run(CancellationToken stoppingToken)
    {
        stoppingToken.Register(Application.Exit);

        _notifyIcon = new NotifyIcon
        {
            Text = "Virtual Desktop Manager",
            Icon = SystemIcons.Application,
            ContextMenuStrip = new ContextMenuStrip(),
            Visible = true
        };
        _notifyIcon.ContextMenuStrip.Items.Add("Exit", null, Exit_Click);

        logger.LogInformation("Tray icon is now visible.");

        Application.Run();
    }

    private void Exit_Click(object? sender, EventArgs e)
    {
        logger.LogInformation("Exit clicked from tray icon. Application is stopping.");
        applicationLifetime.StopApplication();
    }

    public void Dispose()
    {
        if (_notifyIcon != null)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            logger.LogInformation("Tray icon has been removed.");
        }
        GC.SuppressFinalize(this);
    }
}
