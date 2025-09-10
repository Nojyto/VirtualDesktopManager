using VirtualDesktopManager;
using VirtualDesktopManager.Core;
using VirtualDesktopManager.Managers;

var builder = Host.CreateApplicationBuilder(args);

// --- Configuration Setup ---
builder.Services.Configure<List<HotkeyConfig>>(builder.Configuration.GetSection("Hotkeys"));

// --- Dependency Injection Setup ---
builder.Services.AddSingleton<DesktopManager>();
builder.Services.AddSingleton<HotkeyManager>();
builder.Services.AddSingleton<TrayIconManager>();
builder.Services.AddSingleton<WidgetManager>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
