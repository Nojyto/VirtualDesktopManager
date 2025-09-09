using System.Runtime.InteropServices;
using WindowsDesktop;

namespace VirtualDesktopManager;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    // Define Windows message and modifier constants
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_WIN = 0x0008;
    private const uint MOD_CONTROL = 0x0002;

    // Enum to define the types of actions our hotkeys can perform
    private enum HotkeyActionType { SwitchToDesktop, CreateDesktop, DeleteCurrentDesktop }

    // A structure to define our hotkeys, their modifiers, and their actions
    private record HotkeyDefinition(int Id, Keys Key, uint Modifiers, HotkeyActionType Action, int ActionParam = 0);

    private readonly List<HotkeyDefinition> _hotkeys = new()
    {
        // Hotkeys for switching desktops
        new(Id: 1, Keys.S, MOD_WIN | MOD_CONTROL, HotkeyActionType.SwitchToDesktop, ActionParam: 0), // Ctrl+Win+S -> Desktop 1
        new(Id: 2, Keys.T, MOD_WIN | MOD_CONTROL, HotkeyActionType.SwitchToDesktop, ActionParam: 1), // Ctrl+Win+T -> Desktop 2
        new(Id: 3, Keys.G, MOD_WIN | MOD_CONTROL, HotkeyActionType.SwitchToDesktop, ActionParam: 2), // Ctrl+Win+G -> Desktop 3

        // Hotkey for creating a new desktop
        new(Id: 4, Keys.Enter, MOD_WIN | MOD_CONTROL, HotkeyActionType.CreateDesktop), // Ctrl+Win+Enter -> Create New Desktop

        // Hotkey for deleting the current desktop
        new(Id: 5, Keys.D, MOD_WIN | MOD_CONTROL, HotkeyActionType.DeleteCurrentDesktop) // Ctrl+Win+D -> Delete Current Desktop
    };

    public Worker(ILogger<Worker> logger)
    {
        _logger = logger;
    }

    #region Win32 Imports
    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern bool GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [DllImport("user32.dll")]
    private static extern bool PostThreadMessage(uint idThread, uint Msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool TranslateMessage([In] ref MSG lpMsg);

    [DllImport("user32.dll")]
    private static extern IntPtr DispatchMessage([In] ref MSG lpMsg);

    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();

    [StructLayout(LayoutKind.Sequential)]
    public struct MSG
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public Point pt;
    }
    #endregion

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var tcs = new TaskCompletionSource<bool>();

        // We must run the message loop on a Single-Threaded Apartment (STA) thread.
        var messageLoopThread = new Thread(() =>
        {
            try
            {
                MessageLoop(stoppingToken);
                tcs.SetResult(true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Message loop failed.");
                tcs.SetException(ex);
            }
        });

        messageLoopThread.SetApartmentState(ApartmentState.STA);
        messageLoopThread.Start();

        return tcs.Task;
    }

    private void MessageLoop(CancellationToken stoppingToken)
    {
        // When the application is requested to stop, post a WM_QUIT message to our thread.
        stoppingToken.Register(() => PostThreadMessage(GetCurrentThreadId(), 0x0012, IntPtr.Zero, IntPtr.Zero)); // WM_QUIT

        // Register all our defined hotkeys
        foreach (var hotkey in _hotkeys)
        {
            if (RegisterHotKey(IntPtr.Zero, hotkey.Id, hotkey.Modifiers, (uint)hotkey.Key))
            {
                _logger.LogInformation("Registered hotkey: {Action} with ID {Id}", hotkey.Action, hotkey.Id);
            }
            else
            {
                _logger.LogWarning("Failed to register hotkey with ID {Id}. It may already be in use.", hotkey.Id);
            }
        }

        // Standard Windows message loop
        // GetMessage returns false when it receives a WM_QUIT message.
        while (GetMessage(out MSG msg, IntPtr.Zero, 0, 0))
        {
            if (msg.message == WM_HOTKEY)
            {
                int pressedId = msg.wParam.ToInt32();
                _logger.LogInformation("Hotkey pressed: ID {Id}", pressedId);

                var targetHotkey = _hotkeys.FirstOrDefault(h => h.Id == pressedId);
                if (targetHotkey != null)
                {
                    // Perform the action associated with the hotkey
                    switch (targetHotkey.Action)
                    {
                        case HotkeyActionType.SwitchToDesktop:
                            SwitchToDesktop(targetHotkey.ActionParam);
                            break;
                        case HotkeyActionType.CreateDesktop:
                            CreateNewDesktop();
                            break;
                        case HotkeyActionType.DeleteCurrentDesktop:
                            DeleteCurrentDesktop();
                            break;
                    }
                }
            }
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        _logger.LogInformation("Message loop stopped. Cleaning up hotkeys.");
        // Unregister all hotkeys to clean up before the thread exits.
        foreach (var hotkey in _hotkeys)
        {
            UnregisterHotKey(IntPtr.Zero, hotkey.Id);
        }
    }

    private void SwitchToDesktop(int desktopIndex)
    {
        try
        {
            var desktops = VirtualDesktop.GetDesktops();
            if (desktopIndex >= 0)
            {
                // Create desktops until the target index is valid
                while (desktopIndex >= desktops.Length)
                {
                    _logger.LogInformation("Target desktop {Index} does not exist. Creating a new one.", desktops.Length + 1);
                    VirtualDesktop.Create();
                    desktops = VirtualDesktop.GetDesktops(); // Refresh the list
                }

                _logger.LogInformation("Switching to desktop {Index}", desktopIndex + 1);
                desktops[desktopIndex].Switch();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while switching or creating desktops.");
        }
    }

    private void CreateNewDesktop()
    {
        try
        {
            _logger.LogInformation("Creating new desktop.");
            VirtualDesktop.Create();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while creating a new desktop.");
        }
    }

    private void DeleteCurrentDesktop()
    {
        try
        {
            var desktops = VirtualDesktop.GetDesktops();
            if (desktops.Length > 1)
            {
                _logger.LogInformation("Deleting current desktop.");
                var currentDesktop = VirtualDesktop.Current;
                // Important: Switch to another desktop before removing the current one.
                // Switching to the previous one is a common pattern.
                var targetDesktop = desktops.FirstOrDefault(d => d.Id != currentDesktop.Id);
                targetDesktop?.Switch();

                currentDesktop.Remove();
            }
            else
            {
                _logger.LogWarning("Cannot delete the last virtual desktop.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An error occurred while deleting the current desktop.");
        }
    }

    public override Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Virtual Desktop Manager stopping.");
        return base.StopAsync(cancellationToken);
    }
}
