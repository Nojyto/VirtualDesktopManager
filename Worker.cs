using VirtualDesktopManager.Managers;

namespace VirtualDesktopManager;

public class Worker(ILogger<Worker> logger, HotkeyManager hotkeyManager) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tcs = new TaskCompletionSource<bool>();

        var messageLoopThread = new Thread(() =>
        {
            try
            {
                hotkeyManager.Initialize();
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
        logger.LogInformation("Virtual Desktop Manager is stopping.");
        return base.StopAsync(cancellationToken);
    }
}
