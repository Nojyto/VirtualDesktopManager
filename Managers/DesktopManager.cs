using WindowsDesktop;

namespace VirtualDesktopManager.Managers;

public class DesktopManager(ILogger<DesktopManager> logger)
{
    public void SwitchToDesktop(int desktopIndex)
    {
        try
        {
            var desktops = VirtualDesktop.GetDesktops();
            if (desktopIndex >= 0)
            {
                while (desktopIndex >= desktops.Length)
                {
                    logger.LogInformation("Target desktop {Index} does not exist. Creating a new one.", desktops.Length + 1);
                    VirtualDesktop.Create();
                    desktops = VirtualDesktop.GetDesktops();
                }

                logger.LogInformation("Switching to desktop {Index}", desktopIndex + 1);
                desktops[desktopIndex].Switch();
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while switching or creating desktops.");
        }
    }

    public void CreateNewDesktop()
    {
        try
        {
            logger.LogInformation("Creating new desktop.");
            VirtualDesktop.Create();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while creating a new desktop.");
        }
    }

    public void DeleteCurrentDesktop()
    {
        try
        {
            var desktops = VirtualDesktop.GetDesktops();
            if (desktops.Length > 1)
            {
                logger.LogInformation("Deleting current desktop.");
                var currentDesktop = VirtualDesktop.Current;

                var targetDesktop = desktops.FirstOrDefault(d => d.Id != currentDesktop.Id);
                targetDesktop?.Switch();

                currentDesktop.Remove();
            }
            else
            {
                logger.LogWarning("Cannot delete the last virtual desktop.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while deleting the current desktop.");
        }
    }
}
