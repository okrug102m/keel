using System.Diagnostics.CodeAnalysis;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The table the generated registration writes in an application: the tests use it to check the factory path
/// without taking a dependency on the generator of the test assembly.
/// </summary>
internal sealed class TestViewTable : IViewTable
{
    public static readonly TestViewTable Instance = new();

    private TestViewTable()
    {
    }

    public bool TryResolve(
      Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
    {
        switch (viewModelType)
        {
            case var type when type == typeof(HomeViewModel):
                viewType = typeof(HomeView);

                return true;
            case var type when type == typeof(DetailsViewModel):
                viewType = typeof(DetailsView);

                return true;
            case var type when type == typeof(SampleFragment):
                viewType = typeof(SampleFragmentView);

                return true;
            case var type when type == typeof(TitledFragment):
                viewType = typeof(TitledFragmentView);

                return true;
            case var type when type == typeof(NeedsServiceViewModel):
                viewType = typeof(NeedsServiceView);

                return true;
            case var type when type == typeof(ConventionViewModel):
                viewType = typeof(ConventionView);

                return true;
            default:
                viewType = null!;

                return false;
        }
    }
}
