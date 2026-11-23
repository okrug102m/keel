using Android.Runtime;
using Avalonia.Android;

namespace AvaloniaMobile;

/// <summary>
/// Android application object: it starts Avalonia with <see cref="App"/>, which is the ordinary
/// <c>ConfigurableApplication</c> of the framework, so the composition root is the same as on the desktop.
/// </summary>
[Application(Label = "Keel")]
public class AndroidApp : AvaloniaAndroidApplication<App>
{
    /// <summary>
    /// Constructor the Android runtime uses when it creates the object from Java.
    /// </summary>
    /// <param name="javaReference">Handle of the Java object.</param>
    /// <param name="transfer">How the handle is owned.</param>
    public AndroidApp(nint javaReference, JniHandleOwnership transfer)
      : base(javaReference, transfer)
    {
    }
}
