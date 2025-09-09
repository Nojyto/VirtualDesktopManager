namespace VirtualDesktopManager.Core;

public class HotkeyConfig
{
    public required string Key { get; set; }
    public required List<string> Modifiers { get; set; }
    public required string Action { get; set; }
    public int ActionParam { get; set; } = 0;
}
