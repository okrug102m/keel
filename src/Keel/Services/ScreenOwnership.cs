using System.Runtime.CompilerServices;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Владелец экземпляра экрана: один экран не может получить два жизненных цикла от двух стеков или кэшей.
/// </summary>
/// <remarks>
/// Ключ слабый, поэтому таблица не держит экран живым, а значение говорит, какой стек им владеет.
/// Таблица общая на процесс: вложенный стек — отдельный <see cref="NavigationService"/>, и проверка должна
/// видеть владельцев обоих.
/// </remarks>
internal static class ScreenOwnership
{
    private static readonly ConditionalWeakTable<IViewModel, object> Owners = new();
    private static readonly object Gate = new();

    /// <summary>
    /// Записывает владельца экрана.
    /// </summary>
    /// <returns><c>false</c>, когда экран уже принадлежит другому владельцу.</returns>
    public static bool TryClaim(IViewModel viewModel, object owner)
    {
        lock (Gate)
        {
            if (Owners.TryGetValue(viewModel, out var current) && !ReferenceEquals(current, owner))
            {
                return false;
            }

            Owners.AddOrUpdate(viewModel, owner);
            return true;
        }
    }

    /// <summary>
    /// Освобождает запись; экран снова может достаться другому стеку.
    /// </summary>
    public static void Release(IViewModel viewModel)
    {
        lock (Gate)
        {
            Owners.Remove(viewModel);
        }
    }
}
