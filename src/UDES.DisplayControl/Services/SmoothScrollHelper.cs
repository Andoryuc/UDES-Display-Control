using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace UDES.DisplayControl.Services;

/// <summary>
/// Unifica la velocidad y suavidad del desplazamiento vertical con rueda del ratón en todos los controles de la aplicación.
/// </summary>
public static class SmoothScrollHelper
{
    private const double WheelSpeedFactor = 0.85;

    public static readonly DependencyProperty IsEnabledProperty =
        DependencyProperty.RegisterAttached(
            "IsEnabled",
            typeof(bool),
            typeof(SmoothScrollHelper),
            new PropertyMetadata(false, OnIsEnabledChanged));

    public static bool GetIsEnabled(DependencyObject obj) => (bool)obj.GetValue(IsEnabledProperty);
    public static void SetIsEnabled(DependencyObject obj, bool value) => obj.SetValue(IsEnabledProperty, value);

    private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement element)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            ScrollViewer.SetCanContentScroll(d, false);
            element.PreviewMouseWheel -= HandlePreviewMouseWheel;
            element.PreviewMouseWheel += HandlePreviewMouseWheel;
        }
        else
        {
            element.PreviewMouseWheel -= HandlePreviewMouseWheel;
        }
    }

    public static void Attach(UIElement element)
    {
        if (element == null)
        {
            return;
        }

        ScrollViewer.SetCanContentScroll(element, false);
        element.PreviewMouseWheel -= HandlePreviewMouseWheel;
        element.PreviewMouseWheel += HandlePreviewMouseWheel;
    }

    public static void HandlePreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        ScrollViewer? scrollViewer = ResolveScrollViewer(sender as DependencyObject, e.OriginalSource as DependencyObject);
        if (scrollViewer == null)
        {
            return;
        }

        if (scrollViewer.CanContentScroll)
        {
            scrollViewer.CanContentScroll = false;
        }

        if (scrollViewer.ScrollableHeight <= 0)
        {
            return;
        }

        double targetOffset = Math.Clamp(
            scrollViewer.VerticalOffset - (e.Delta * WheelSpeedFactor),
            0.0,
            scrollViewer.ScrollableHeight);

        scrollViewer.ScrollToVerticalOffset(targetOffset);
        e.Handled = true;
    }

    private static ScrollViewer? ResolveScrollViewer(DependencyObject? senderObj, DependencyObject? originalSource)
    {
        if (originalSource != null)
        {
            var ancestorCombo = FindAncestor<ComboBoxItem>(originalSource);
            if (ancestorCombo != null)
            {
                return null;
            }
        }

        if (senderObj is ScrollViewer directSv)
        {
            return directSv;
        }

        if (senderObj != null)
        {
            var descendant = FindDescendant<ScrollViewer>(senderObj);
            if (descendant != null)
            {
                return descendant;
            }

            var ancestor = FindAncestor<ScrollViewer>(senderObj);
            if (ancestor != null)
            {
                return ancestor;
            }
        }

        return originalSource != null ? FindAncestor<ScrollViewer>(originalSource) : null;
    }

    public static T? FindDescendant<T>(DependencyObject? current) where T : DependencyObject
    {
        if (current == null)
        {
            return null;
        }

        if (current is Visual || current is Visual3D)
        {
            int count = VisualTreeHelper.GetChildrenCount(current);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(current, i);
                if (child is T match)
                {
                    return match;
                }

                var nested = FindDescendant<T>(child);
                if (nested != null)
                {
                    return nested;
                }
            }
        }

        return null;
    }

    public static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T match)
            {
                return match;
            }

            current = current is Visual || current is Visual3D
                ? VisualTreeHelper.GetParent(current)
                : LogicalTreeHelper.GetParent(current);
        }

        return null;
    }
}
