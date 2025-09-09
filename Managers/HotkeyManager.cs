using Microsoft.Extensions.Options;
using VirtualDesktopManager.Core;
using static VirtualDesktopManager.Core.NativeMethods;
namespace VirtualDesktopManager.Managers;

public class HotkeyManager(
    ILogger<HotkeyManager> logger,
    DesktopManager desktopManager,
    IOptions<List<HotkeyConfig>> hotkeyOptions)
{
    private enum HotkeyActionType { SwitchToDesktop, CreateDesktop, DeleteCurrentDesktop, CloseApplication }
    private record HotkeyDefinition(int Id, Keys Key, uint Modifiers, HotkeyActionType Action, int ActionParam = 0);

    private readonly List<HotkeyDefinition> _hotkeys = [];

    public void Initialize()
    {
        var configuredHotkeys = hotkeyOptions.Value;
        if (configuredHotkeys == null || configuredHotkeys.Count == 0)
        {
            logger.LogWarning("No hotkeys found in appsettings.json. The application will have no functionality.");
            return;
        }

        int currentId = 1;
        foreach (var config in configuredHotkeys)
        {
            if (Enum.TryParse<Keys>(config.Key, true, out var key) &&
                Enum.TryParse<HotkeyActionType>(config.Action, true, out var action))
            {
                var modifiers = ParseModifiers(config.Modifiers);
                _hotkeys.Add(new(currentId++, key, modifiers, action, config.ActionParam));
            }
            else
            {
                logger.LogError("Failed to parse hotkey from configuration: Key={Key}, Action={Action}", config.Key, config.Action);
            }
        }
    }

    private static uint ParseModifiers(List<string> modifiers)
    {
        uint modMask = 0;
        foreach (var mod in modifiers)
        {
            switch (mod.ToLower())
            {
                case "win":
                    modMask |= MOD_WIN;
                    break;
                case "ctrl":
                    modMask |= MOD_CONTROL;
                    break;
                case "shift":
                    modMask |= MOD_SHIFT;
                    break;
                case "alt":
                    modMask |= MOD_ALT;
                    break;
                case "meh":
                    modMask |= MOD_CONTROL | MOD_SHIFT | MOD_ALT;
                    break;
                case "hypr":
                    modMask |= MOD_CONTROL | MOD_SHIFT | MOD_ALT | MOD_WIN;
                    break;
                default:
                    break;
            }
        }
        return modMask;
    }

    public void MessageLoop(CancellationToken stoppingToken)
    {
        stoppingToken.Register(() => PostThreadMessage(GetCurrentThreadId(), WM_QUIT, IntPtr.Zero, IntPtr.Zero));
        RegisterAllHotkeys();

        while (GetMessage(out MSG msg, IntPtr.Zero, 0, 0))
        {
            if (msg.message == WM_HOTKEY) ProcessHotkey(msg.wParam.ToInt32());
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        logger.LogInformation("Message loop stopped. Cleaning up hotkeys.");
        UnregisterAllHotkeys();
    }

    private void ProcessHotkey(int id)
    {
        var targetHotkey = _hotkeys.FirstOrDefault(h => h.Id == id);
        if (targetHotkey != null)
        {
            logger.LogInformation("Hotkey pressed: {Action} ({Param})", targetHotkey.Action, targetHotkey.ActionParam);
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
                case HotkeyActionType.CloseApplication:
                    logger.LogInformation("Shutdown hotkey pressed. Application is stopping.");
                    PostThreadMessage(GetCurrentThreadId(), WM_QUIT, IntPtr.Zero, IntPtr.Zero);
                    break;
            }
        }
    }

    private void RegisterAllHotkeys()
    {
        foreach (var hotkey in _hotkeys)
        {
            if (RegisterHotKey(IntPtr.Zero, hotkey.Id, hotkey.Modifiers, (uint)hotkey.Key))
                logger.LogInformation("Registered hotkey: {Action} with ID {Id}", hotkey.Action, hotkey.Id);
            else
                logger.LogWarning("Failed to register hotkey with ID {Id}. It may already be in use.", hotkey.Id);
        }
    }

    private void UnregisterAllHotkeys()
    {
        foreach (var hotkey in _hotkeys) UnregisterHotKey(IntPtr.Zero, hotkey.Id);
    }
}
