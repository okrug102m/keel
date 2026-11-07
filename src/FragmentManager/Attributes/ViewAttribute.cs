using System;

namespace FragmentManager.Attributes
{
  /// <summary>Binds a view model to the view used to render it.</summary>
  [AttributeUsage(AttributeTargets.Class, Inherited = true)]
  public sealed class ViewAttribute : Attribute
  {
    public ViewAttribute(Type viewType)
    {
      ViewType = viewType ?? throw new ArgumentNullException(nameof(viewType));
    }

    public Type ViewType { get; }
  }
}
