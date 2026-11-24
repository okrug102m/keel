namespace Keel.Services.Layout;

/// <summary>
/// Part of the host a notch, a punch hole or a system bar covers. Zero means no safe area at all, which is
/// the ordinary desktop case.
/// </summary>
internal readonly record struct SafeArea(double Left, double Top, double Right, double Bottom);
