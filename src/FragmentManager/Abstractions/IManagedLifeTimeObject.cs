namespace FragmentManager.Abstractions
{
  /// <summary>A managed object that can additionally be paused and resumed.</summary>
  public interface IManagedLifeTimeObject : IInternalManagedObject
  {
    void OnPause();

    void OnResume();
  }
}
