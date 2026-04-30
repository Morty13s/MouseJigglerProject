using MouseJiggler.Models;

namespace MouseJiggler.Services;

public class WindowEnumerator
{
    private const uint GA_ROOTOWNER   = 3;
    private const int  GWL_EXSTYLE    = -20;
    private const long WS_EX_TOOLWINDOW = 0x00000080L;
    private const long WS_EX_APPWINDOW  = 0x00040000L;

    public List<WindowItem> GetVisibleWindows()
    {
        var windows = new List<WindowItem>();

        Win32Api.EnumWindows((hWnd, _) =>
        {
            if (!IsAltTabWindow(hWnd)) return true;

            int len = Win32Api.GetWindowTextLength(hWnd);
            if (len == 0) return true;

            var sb = new System.Text.StringBuilder(len + 1);
            Win32Api.GetWindowText(hWnd, sb, sb.Capacity);
            string title = sb.ToString().Trim();

            if (!string.IsNullOrEmpty(title))
                windows.Add(new WindowItem { Handle = hWnd, Title = title });

            return true;
        }, IntPtr.Zero);

        return windows.OrderBy(w => w.Title).ToList();
    }

    private static bool IsAltTabWindow(IntPtr hWnd)
    {
        if (!Win32Api.IsWindowVisible(hWnd)) return false;

        long exStyle  = Win32Api.GetWindowLongPtr(hWnd, GWL_EXSTYLE);
        bool isTool   = (exStyle & WS_EX_TOOLWINDOW) != 0;
        bool isApp    = (exStyle & WS_EX_APPWINDOW)  != 0;

        // WS_EX_APPWINDOW always forces the window into the taskbar
        if (isApp) return true;

        // Tool windows (floating palettes, notification popups) are excluded
        if (isTool) return false;

        // Must be a root-owner window (not a popup owned by another window)
        return Win32Api.GetAncestor(hWnd, GA_ROOTOWNER) == hWnd;
    }
}
