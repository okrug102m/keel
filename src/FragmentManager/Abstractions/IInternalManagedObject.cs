namespace FragmentManager.Abstractions
{
  /// <summary>Lifecycle callbacks invoked by the framework, not by application code.</summary>
  public interface IInternalManagedObject
  {
    void OnCreated();

    void OnDestroy();
  }
}
