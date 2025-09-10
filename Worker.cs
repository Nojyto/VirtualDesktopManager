using VirtualDesktopManager.Managers;

namespace VirtualDesktopManager;

public class Worker(
    ILogger<Worker> logger,
    HotkeyManager hotkeyManager,
    TrayIconManager trayIconManager,
    IHostApplicationLifetime applicationLifetime) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            hotkeyManager.Initialize();

            var hotkeyLoopTask = RunOnNewStaThread(() => hotkeyManager.MessageLoop(stoppingToken));
            var trayIconTask = RunOnNewStaThread(() => trayIconManager.Run(stoppingToken));

            await Task.WhenAny(hotkeyLoopTask, trayIconTask);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An unhandled exception occurred in the worker.");
        }
        finally
        {
            if (!stoppingToken.IsCancellationRequested)
            {
                applicationLifetime.StopApplication();
            }
        }
    }

    private static Task RunOnNewStaThread(Action action)
    {
        var tcs = new TaskCompletionSource();
        var thread = new Thread(() =>
        {
            try
            {
                action();
                tcs.SetResult();
            }
            catch (Exception ex)
            {
                tcs.SetException(ex);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return tcs.Task;
    }
}
