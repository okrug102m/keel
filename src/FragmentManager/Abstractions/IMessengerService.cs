using System;

namespace FragmentManager.Abstractions
{
  /// <summary>In-process publish/subscribe channel.</summary>
  public interface IMessengerService : IDisposable
  {
    /// <summary>
    /// Delivers <paramref name="message"/> to every subscriber of <typeparamref name="T"/>
    /// and throws <see cref="AggregateException"/> if any handler failed.
    /// </summary>
    void Publish<T>(T message);

    void Subscribe<T>(Action<T> handler);

    void Unsubscribe<T>(Action<T> handler);
  }
}
