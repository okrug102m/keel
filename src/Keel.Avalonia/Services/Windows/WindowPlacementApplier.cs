using Avalonia;
using Avalonia.Controls;
using Avalonia.Platform;

namespace Keel.Services.Windows;

/// <summary>
/// Applies <see cref="WindowOptions"/> to a window and remembers its placement: geometry, screens and DPI stay
/// out of <see cref="WindowService"/>, which only owns the window lifecycle and the open list.
/// </summary>
internal sealed class WindowPlacementApplier
{
    private readonly IWindowPlacementStore _placements;

    public WindowPlacementApplier(IWindowPlacementStore placements)
    {
        ArgumentNullException.ThrowIfNull(placements);
        _placements = placements;
    }

    public void Apply(Window window, object viewModel, WindowOptions options, Window? owner)
    {
        window.Title = options.Title ?? (viewModel as IWindowTitle)?.Title ?? string.Empty;
        window.CanResize = options.Resizable;
        window.MinWidth = options.MinWidth ?? 0;
        window.MinHeight = options.MinHeight ?? 0;

        if (options.SizeToContent)
        {
            // Size to content: Width and Height become a cap instead of a fixed size.
            window.SizeToContent = SizeToContent.WidthAndHeight;

            if (options.Width is { } maxWidth)
            {
                window.MaxWidth = maxWidth;
            }

            if (options.Height is { } maxHeight)
            {
                window.MaxHeight = maxHeight;
            }
        }
        else
        {
            window.SizeToContent = SizeToContent.Manual;

            if (options.Width is { } width)
            {
                window.Width = width;
            }

            if (options.Height is { } height)
            {
                window.Height = height;
            }
        }

        var state = options.RememberPlacement ? _placements.TryGet(options.Id ?? string.Empty) : null;

        if (state is null)
        {
            window.WindowStartupLocation = options.Placement == WindowPlacement.CenterOwner && owner is not null
              ? WindowStartupLocation.CenterOwner
              : WindowStartupLocation.CenterScreen;

            return;
        }

        window.WindowStartupLocation = WindowStartupLocation.Manual;

        // The saved point decides which monitor the window belongs to, and that monitor decides the scale:
        // a dialog the user moved to a screen with another DPI comes back there instead of on the owner.
        var screen = ScreenFor(owner, state) ?? Screen(owner);
        var scale = ScaleOf(screen, owner);

        SetPosition(window, state.Left, state.Top, scale);

        if (!options.SizeToContent)
        {
            window.Width = state.Width;
            window.Height = state.Height;
        }

        Clamp(window, screen, scale);
    }

    /// <summary>
    /// Finds the monitor the saved state belongs to: the coordinates are logical, so each screen is tried
    /// with its own scale, and the one that contains the resulting point wins.
    /// </summary>
    private static Screen? ScreenFor(Window? owner, WindowPlacementState state)
    {
        var screens = owner?.Screens;

        if (screens is null)
        {
            return null;
        }

        foreach (var screen in screens.All)
        {
            var scale = screen.Scaling > 0 ? screen.Scaling : 1;
            var point = new PixelPoint((int)Math.Round(state.Left * scale), (int)Math.Round(state.Top * scale));

            if (screen.Bounds.Contains(point) || screen.WorkingArea.Contains(point))
            {
                return screen;
            }
        }

        return null;
    }

    private static double ScaleOf(Screen? screen, Window? owner)
    {
        var chosen = screen ?? Screen(owner);

        return chosen is { Scaling: > 0 } ? chosen.Scaling : 1;
    }

    private static double Scaling(Window? owner)
    {
        var screen = Screen(owner);

        return screen is { Scaling: > 0 } ? screen.Scaling : 1;
    }

    private static Screen? Screen(Window? owner)
    {
        var screens = owner?.Screens;

        if (screens is null)
        {
            return null;
        }

        return (owner is not null ? screens.ScreenFromWindow(owner) : null) ?? screens.Primary;
    }

    private static void SetPosition(Window window, double left, double top, double scale)
    {
        window.Position = new PixelPoint(
          (int)Math.Round(left * scale),
          (int)Math.Round(top * scale));
    }

    private static void Clamp(Window window, Screen? screen, double scale)
    {
        if (screen is null)
        {
            return;
        }

        // WorkingArea comes in physical pixels, window coordinates are logical.
        var minLeft = screen.WorkingArea.X / scale;
        var minTop = screen.WorkingArea.Y / scale;
        var right = minLeft + (screen.WorkingArea.Width / scale);
        var bottom = minTop + (screen.WorkingArea.Height / scale);
        var width = SizeOf(window.Width, window.Bounds.Width, window.DesiredSize.Width);
        var height = SizeOf(window.Height, window.Bounds.Height, window.DesiredSize.Height);
        var maxLeft = right;
        var maxTop = bottom;

        if (width > 0)
        {
            window.Width = Math.Min(width, right - minLeft);
            maxLeft = right - window.Width;
        }

        if (height > 0)
        {
            window.Height = Math.Min(height, bottom - minTop);
            maxTop = bottom - window.Height;
        }

        // With SizeToContent the size is NaN until layout; clamping against the work-area edge would move a
        // remembered position into the corner. Only the lower bound applies when the size is not known yet.
        var x = Math.Clamp(window.Position.X / scale, minLeft, Math.Max(minLeft, maxLeft));
        var y = Math.Clamp(window.Position.Y / scale, minTop, Math.Max(minTop, maxTop));

        window.Position = new PixelPoint(
          (int)Math.Round(x * scale),
          (int)Math.Round(y * scale));
    }

    private static double SizeOf(double declared, double bounds, double desired)
    {
        if (double.IsFinite(declared) && declared > 0)
        {
            return declared;
        }

        if (double.IsFinite(bounds) && bounds > 0)
        {
            return bounds;
        }

        return double.IsFinite(desired) && desired > 0 ? desired : 0;
    }

    public void Remember(Window window, WindowOptions options)
    {
        if (!options.RememberPlacement || string.IsNullOrEmpty(options.Id))
        {
            return;
        }

        // The position of the window is physical, its screen owns the scale that turns it into the logical
        // values the store keeps: the main window may sit on a monitor with another DPI.
        var scale = Scaling(window);

        _placements.Save(
          options.Id,
          new WindowPlacementState
          {
              Left = window.Position.X / scale,
              Top = window.Position.Y / scale,
              Width = window.Width,
              Height = window.Height,
          });
    }
}
