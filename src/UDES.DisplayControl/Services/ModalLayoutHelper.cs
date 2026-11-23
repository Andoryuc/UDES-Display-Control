using System.Windows;

namespace UDES.DisplayControl.Services;

public static class ModalLayoutHelper
{
    public static void ClampToWorkArea(Window window)
    {
        if (window == null)
        {
            return;
        }

        Rect workArea = SystemParameters.WorkArea;
        double maxW = Math.Max(360.0, workArea.Width - 24.0);
        double maxH = Math.Max(340.0, workArea.Height - 24.0);

        window.MaxWidth = maxW;
        window.MaxHeight = maxH;

        if (window.MinWidth > maxW)
        {
            window.MinWidth = maxW;
        }
        if (window.MinHeight > maxH)
        {
            window.MinHeight = maxH;
        }

        if (!double.IsNaN(window.Width) && window.Width > maxW)
        {
            window.Width = maxW;
        }
        if (!double.IsNaN(window.Height) && window.Height > maxH)
        {
            window.Height = maxH;
        }

        window.Loaded -= Window_LoadedClamp;
        window.Loaded += Window_LoadedClamp;
    }

    private static void Window_LoadedClamp(object sender, RoutedEventArgs e)
    {
        if (sender is not Window window)
        {
            return;
        }

        Rect workArea = SystemParameters.WorkArea;
        double maxW = Math.Max(360.0, workArea.Width - 24.0);
        double maxH = Math.Max(340.0, workArea.Height - 24.0);

        if (window.ActualWidth > maxW)
        {
            window.Width = maxW;
        }
        if (window.ActualHeight > maxH)
        {
            window.Height = maxH;
        }

        double w = window.ActualWidth > 0 ? window.ActualWidth : (double.IsNaN(window.Width) ? 480.0 : window.Width);
        double h = window.ActualHeight > 0 ? window.ActualHeight : (double.IsNaN(window.Height) ? 420.0 : window.Height);

        if (window.Left < workArea.Left + 8 || window.Left + w > workArea.Right - 8)
        {
            window.Left = Math.Max(workArea.Left + 8, workArea.Left + (workArea.Width - w) / 2.0);
        }

        if (window.Top < workArea.Top + 8 || window.Top + h > workArea.Bottom - 8)
        {
            window.Top = Math.Max(workArea.Top + 8, workArea.Top + (workArea.Height - h) / 2.0);
        }
    }
}
