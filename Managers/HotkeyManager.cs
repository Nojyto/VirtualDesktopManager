using static VirtualDesktopManager.Core.Win32;

namespace VirtualDesktopManager.Managers;

public class HotkeyManager(ILogger<HotkeyManager> logger, DesktopManager desktopManager)
{

    private enum HotkeyActionType { SwitchToDesktop, CreateDesktop, DeleteCurrentDesktop }
    private record HotkeyDefinition(int Id, Keys Key, uint Modifiers, HotkeyActionType Action, int ActionParam = 0);

    private readonly List<HotkeyDefinition> _hotkeys =
    [
        new(Id: 1, Keys.S, MOD_WIN | MOD_CONTROL, HotkeyActionType.SwitchToDesktop, ActionParam: 0),
        new(Id: 2, Keys.T, MOD_WIN | MOD_CONTROL, HotkeyActionType.SwitchToDesktop, ActionParam: 1),
        new(Id: 3, Keys.G, MOD_WIN | MOD_CONTROL, HotkeyActionType.SwitchToDesktop, ActionParam: 2),
        new(Id: 4, Keys.Enter, MOD_WIN | MOD_CONTROL, HotkeyActionType.CreateDesktop),
        new(Id: 5, Keys.D, MOD_WIN | MOD_CONTROL, HotkeyActionType.DeleteCurrentDesktop)
    ];

    public void MessageLoop(CancellationToken stoppingToken)
    {
        stoppingToken.Register(() => PostThreadMessage(GetCurrentThreadId(), 0x0012, IntPtr.Zero, IntPtr.Zero));

        RegisterAllHotkeys();

        while (GetMessage(out MSG msg, IntPtr.Zero, 0, 0))
        {
            if (msg.message == WM_HOTKEY)
            {
                ProcessHotkey(msg.wParam.ToInt32());
            }
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        logger.LogInformation("Message loop stopped. Cleaning up hotkeys.");
        UnregisterAllHotkeys();
    }

    private void ProcessHotkey(int id)
    {
        logger.LogInformation("Hotkey pressed: ID {Id}", id);

        var targetHotkey = _hotkeys.FirstOrDefault(h => h.Id == id);
        if (targetHotkey != null)
        {
            switch (targetHotkey.Action)
            {
                case HotkeyActionType.SwitchToDesktop:
                    desktopManager.SwitchToDesktop(targetHotkey.ActionParam);
                    break;
                case HotkeyActionType.CreateDesktop:
                    desktopManager.CreateNewDesktop();
                    break;
                case HotkeyActionType.DeleteCurrentDesktop:
                    desktopManager.DeleteCurrentDesktop();
                    break;
            }
        }
    }

    private void RegisterAllHotkeys()
    {
        foreach (var hotkey in _hotkeys)
        {
            if (RegisterHotKey(IntPtr.Zero, hotkey.Id, hotkey.Modifiers, (uint)hotkey.Key))
            {
                logger.LogInformation("Registered hotkey: {Action} with ID {Id}", hotkey.Action, hotkey.Id);
            }
            else
            {
                logger.LogWarning("Failed to register hotkey with ID {Id}. It may already be in use.", hotkey.Id);
            }
        }
    }

    private void UnregisterAllHotkeys()
    {
        foreach (var hotkey in _hotkeys)
        {
            UnregisterHotKey(IntPtr.Zero, hotkey.Id);
        }
    }
}
