using System.Windows;
using System.Windows.Interop;
using Window = HandyControl.Controls.Window;

namespace GpBackdoor.Windows;

public static class WindowExtensions
{
    private const int WmSyscommand = 0x0112;
    
    private const int ScMove = 0xF010;
    private const int ScSize = 0xF000;
    private const int ScSizeBottom = 0xF006;
    private const int ScSizeBottomRight = 0xF008;
    
    extension(Window window)
    {
        internal void DisableMovement()
        {
            var hwndSource = PresentationSource.FromVisual(window) as HwndSource;
            hwndSource?.AddHook((_, msg, wParam, _, ref handled) =>
            {
                if (msg != WmSyscommand) return IntPtr.Zero;
        
                var command = wParam.ToInt32() & 0xfff0;
                if (command is ScMove)
                {
                    handled = true;
                }
        
                return IntPtr.Zero;
            });
        }
        
        internal void OnlyBottomResize()
        {
            var hwndSource = PresentationSource.FromVisual(window) as HwndSource;
            hwndSource?.AddHook((_, msg, wParam, _, ref handled) =>
            {
                if (msg != WmSyscommand) return IntPtr.Zero;

                var command = wParam.ToInt32();
                if (command is >= ScSize and <= ScSizeBottomRight and not ScSizeBottom)
                {
                    handled = true;
                }
                
                return IntPtr.Zero;
            });
        }
    }
}