using VirtualDesktopManager.Core;
using WindowsDesktop;

namespace VirtualDesktopManager.Managers;

public class WidgetManager(ILogger<WidgetManager> logger) : IDisposable
{
    private Form? _widgetForm;
    private Label? _desktopLabel;

    public void Run(CancellationToken stoppingToken)
    {
        stoppingToken.Register(Application.Exit);

        _widgetForm = new Form
        {
            Text = "Desktop Widget",
            Width = 60,
            Height = 30,
            BackColor = Color.Black,
            FormBorderStyle = FormBorderStyle.None,
            ShowInTaskbar = false,
            TopMost = true,
            StartPosition = FormStartPosition.Manual
        };

        _desktopLabel = new Label
        {
            Text = "?",
            Font = new Font("Segoe UI", 12, FontStyle.Bold),
            ForeColor = Color.White,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        _widgetForm.Controls.Add(_desktopLabel);

        IntPtr taskbarHandle = NativeMethods.FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
        if (taskbarHandle != IntPtr.Zero)
        {
            NativeMethods.SetParent(_widgetForm.Handle, taskbarHandle);
        }

        PositionWidgetOnTaskbar(taskbarHandle);

        int initialFormStyle = NativeMethods.GetWindowLong(_widgetForm.Handle, NativeMethods.GWL_EXSTYLE);
        NativeMethods.SetWindowLong(_widgetForm.Handle, NativeMethods.GWL_EXSTYLE, initialFormStyle | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_TOOLWINDOW);

        if (_desktopLabel != null)
        {
            int initialLabelStyle = NativeMethods.GetWindowLong(_desktopLabel.Handle, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(_desktopLabel.Handle, NativeMethods.GWL_EXSTYLE, initialLabelStyle | NativeMethods.WS_EX_TRANSPARENT);
        }

        VirtualDesktop.CurrentChanged += OnCurrentDesktopChanged;
        UpdateDesktopText();

        logger.LogInformation("Taskbar widget is now visible.");
        Application.Run(_widgetForm);
    }

    private void OnCurrentDesktopChanged(object? sender, VirtualDesktopChangedEventArgs e)
    {
        _widgetForm?.Invoke(new Action(UpdateDesktopText));
    }

    private void UpdateDesktopText()
    {
        try
        {
            var desktops = VirtualDesktop.GetDesktops();
            var current = VirtualDesktop.Current;
            for (int i = 0; i < desktops.Length; i++)
            {
                if (desktops[i].Id == current.Id)
                {
                    if (_desktopLabel != null)
                    {
                        _desktopLabel.Text = $"D{i + 1}";
                    }
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to update desktop text.");
            if (_desktopLabel != null) _desktopLabel.Text = "ERR";
        }
    }

    private void PositionWidgetOnTaskbar(IntPtr taskbarHandle)
    {
        if (_widgetForm == null || taskbarHandle == IntPtr.Zero) return;

        NativeMethods.GetWindowRect(taskbarHandle, out var rect);
        _widgetForm.Left = rect.Left + 50;
        _widgetForm.Top = rect.Top;
        _widgetForm.Height = rect.Bottom - rect.Top;
    }

    public void Dispose()
    {
        VirtualDesktop.CurrentChanged -= OnCurrentDesktopChanged;
        _widgetForm?.Dispose();
        GC.SuppressFinalize(this);
    }
}
