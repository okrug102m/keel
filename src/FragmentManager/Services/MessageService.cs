using System;
using System.Collections.Generic;
using System.Linq;
using FragmentManager.Abstractions;

namespace FragmentManager.Services
{
  /// <inheritdoc />
  public sealed class MessageService : IMessengerService
  {
    private readonly object gate = new object();
    private readonly Dictionary<Type, List<Delegate>> subscribers = new Dictionary<Type, List<Delegate>>();

    public void Subscribe<T>(Action<T> handler)
    {
      if (handler == null)
        throw new ArgumentNullException(nameof(handler));

      lock (gate)
      {
        if (!subscribers.TryGetValue(typeof(T), out var handlers))
        {
          handlers = new List<Delegate>();
          subscribers.Add(typeof(T), handlers);
        }

        handlers.Add(handler);
      }
    }

    public void Unsubscribe<T>(Action<T> handler)
    {
      if (handler == null)
        throw new ArgumentNullException(nameof(handler));

      lock (gate)
      {
        if (!subscribers.TryGetValue(typeof(T), out var handlers))
          return;

        handlers.Remove(handler);
        if (handlers.Count == 0)
          subscribers.Remove(typeof(T));
      }
    }

    public void Publish<T>(T message)
    {
      Delegate[] handlers;
      lock (gate)
      {
        if (!subscribers.TryGetValue(typeof(T), out var handlersForType) || handlersForType.Count == 0)
          return;

        handlers = handlersForType.ToArray();
      }

      List<Exception>? errors = null;
      foreach (var handler in handlers)
      {
        try
        {
          ((Action<T>)handler)(message);
        }
        catch (Exception exception)
        {
          (errors ??= new List<Exception>()).Add(exception);
        }
      }

      if (errors != null)
        throw new AggregateException("One or more message handlers failed.", errors);
    }

    public void Dispose()
    {
      lock (gate)
      {
        subscribers.Clear();
      }
    }
  }
}
