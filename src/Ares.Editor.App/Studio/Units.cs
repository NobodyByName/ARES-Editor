namespace Ares.Editor.App.Studio;

/// <summary>Turns the numbers of the content files into those shown, and back, without rounding noise.</summary>
public static class Units
{
    /// <summary>The number to show.</summary>
    /// <param name="stored">The file's number, or null.</param>
    /// <param name="scale">What to multiply it by.</param>
    /// <returns>The number, or null.</returns>
    public static double? Shown(double? stored, decimal scale) => stored is not { } value ? null : scale == 1 || Math.Abs(value) > 1e15 ? value : (double)((decimal)value * scale);

    /// <summary>The number for the file.</summary>
    /// <param name="shown">The number shown.</param>
    /// <param name="scale">What the file's number is multiplied by to be shown.</param>
    /// <returns>The number.</returns>
    public static double Stored(double shown, decimal scale) => scale == 1 || Math.Abs(shown) > 1e15 ? shown : (double)Math.Round((decimal)shown / scale, 8);
}
