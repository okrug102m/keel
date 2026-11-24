using Keel.Notifications.Android;
using Microsoft.Extensions.DependencyInjection;


namespace Keel.Extensions.DependencyInjection;

/// <summary>
/// Registration of the rich notification package.
/// </summary>
/// <remarks>
/// Call it after <c>AddKeelAndroid</c>, with the activity that call received: the notifications, the buttons
/// and the reply all return to that activity, and <c>AddKeelAndroid</c> keeps the plain notification port of
/// the same object. A registration of <see cref="IRichNotificationService"/> the application made itself wins,
/// before or after this call, as every port of Keel does.
/// </remarks>
public static class RichNotificationsServiceCollectionExtensions
{
    /// <summary>
    /// Puts <see cref="IRichNotificationService"/> into the container, bound to <paramref name="activity"/>.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="activity">Activity every notification of the service returns to.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelRichNotifications(
      this IServiceCollection services,
      Activity activity)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(activity);

        RichNotificationRegistration.Register(services, _ => new AndroidRichNotificationService(activity));

        return services;
    }
}
