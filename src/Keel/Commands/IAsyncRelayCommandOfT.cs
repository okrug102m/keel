namespace Keel.Commands;

/// <summary>
/// Asynchronous command with a typed parameter.
/// </summary>
/// <typeparam name="T">Type of the parameter; <c>null</c> is passed as <c>default</c>.</typeparam>
public interface IAsyncRelayCommand<in T> : IAsyncRelayCommand, IRelayCommand<T>
{
    /// <summary>
    /// Starts the execution with <paramref name="parameter"/> and returns the task that represents it.
    /// </summary>
    Task ExecuteAsync(T? parameter);
}
