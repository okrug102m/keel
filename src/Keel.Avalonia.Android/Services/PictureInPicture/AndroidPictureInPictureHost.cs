using Android.Content.PM;
using Android.Util;
using Keel.Abstractions.Services;


namespace Keel.Services.PictureInPicture;

/// <summary>
/// <see cref="IPictureInPictureHost"/> for Android: asks the system to put the current activity into the
/// picture-in-picture window and reports whether it agreed.
/// </summary>
/// <remarks>
/// The system mode shows the whole activity, so <see cref="TryEnter"/> only asks for it; the application
/// switches its own view to the call screen, exactly as it does for the in-application overlay. Nothing here
/// knows which view model that is, which is why the parameter is not used.
/// </remarks>
public sealed class AndroidPictureInPictureHost : IPictureInPictureHost, IKeelDefault
{
    // The system allows an aspect ratio from 1:2.39 to 2.39:1; anything else it rejects.
    private const double NarrowestRatio = 1d / 2.39d;
    private const double WidestRatio = 2.39d;
    private const int MinimumAndroidVersion = 26;

    private readonly Activity _activity;

    /// <summary>
    /// Creates the host over the activity whose window becomes the small one.
    /// </summary>
    /// <param name="activity">Running activity of the application.</param>
    public AndroidPictureInPictureHost(Activity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        _activity = activity;
    }

    /// <inheritdoc />
    public bool IsSupported
    {
        get
        {
            return OperatingSystem.IsAndroidVersionAtLeast(MinimumAndroidVersion)
              && _activity.PackageManager?.HasSystemFeature(PackageManager.FeaturePictureInPicture) == true
              && !_activity.IsFinishing;
        }
    }

    /// <inheritdoc />
    public bool TryEnter(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        if (!IsSupported)
        {
            return false;
        }

        var builder = new PictureInPictureParams.Builder();
        builder.SetAspectRatio(Ratio());

        if (builder.Build() is not { } parameters)
        {
            return false;
        }

        return _activity.EnterPictureInPictureMode(parameters);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The system owns the mode: the user leaves it by closing the small window or returning to the
    /// application, so there is nothing to stop from here.
    /// </remarks>
    public void Exit()
    {
    }

    private Rational Ratio()
    {
        var width = _activity.Window?.DecorView?.Width ?? 0;
        var height = _activity.Window?.DecorView?.Height ?? 0;

        if (width <= 0 || height <= 0)
        {
            return new Rational(1, 1);
        }

        var ratio = (double)width / height;

        if (ratio < NarrowestRatio)
        {
            return new Rational(1, (int)Math.Round(1 / NarrowestRatio));
        }

        return ratio > WidestRatio
          ? new Rational((int)Math.Round(WidestRatio), 1)
          : new Rational(width, height);
    }
}
