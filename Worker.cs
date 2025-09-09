namespace VirtualDesktopManager;

public class Worker(ILogger<Worker> logger, ILoggerFactory loggerFactory) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tcs = new TaskCompletionSource<bool>();

        var messageLoopThread = new Thread(() =>
        {
            try
            {
                var desktopManager = new Managers.DesktopManager(loggerFactory.CreateLogger<Managers.DesktopManager>());
                var hotkeyManager = new Managers.HotkeyManager(loggerFactory.CreateLogger<Managers.HotkeyManager>(), desktopManager);

                hotkeyManager.MessageLoop(stoppingToken);
                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Message loop thread failed catastrophically.");
                tcs.SetException(ex);
            }
        });

        messageLoopThread.SetApartmentState(ApartmentState.STA);
        messageLoopThread.Start();

        return tcs.Task;
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        logger.LogInformation("Virtual Desktop Manager stopping.");
        return base.StopAsync(cancellationToken);
    }
}
