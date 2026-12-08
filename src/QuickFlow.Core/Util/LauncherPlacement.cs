namespace QuickFlow.Core.Util;

/// <summary>Where the launcher goes on a monitor. All values are physical pixels.</summary>
public static class LauncherPlacement
{
    /// <summary>Top-left corner that centers a window of the given size in the work area (kept inside it).</summary>
    public static (int X, int Y) Center(int left, int top, int right, int bottom, int width, int height)
    {
        var x = left + (right - left - width) / 2;
        var y = top + (bottom - top - height) / 2;
        return (Math.Max(left, x), FitVertically(y, height, top, bottom));
    }

    /// <summary>Moves a window up just enough that its bottom edge stays inside the work area.</summary>
    public static int FitVertically(int y, int height, int top, int bottom)
    {
        if (y + height > bottom) y = bottom - height;
        return Math.Max(top, y);
    }
}
