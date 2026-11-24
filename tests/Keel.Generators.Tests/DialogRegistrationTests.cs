using Xunit;

namespace Keel.Generators.Tests;

public class DialogRegistrationTests
{
    [Fact]
    public void DialogsOfTheAssembly_BecomeTheTable()
    {
        var text = GeneratorHarness.Generate(Dialogs, new RegistrationGenerator());

        Assert.Contains("global::Keel.Abstractions.IDialogTable", text);
        Assert.Contains("case \"confirm-discard\":", text);
        Assert.Contains("case \"custom\":", text);
        Assert.Contains("viewModelType = typeof(global::Sample.ConfirmDialog);", text);
        Assert.Contains("AddSingleton<", text);
    }

    [Fact]
    public void TheGeneratedTable_Compiles()
    {
        Assert.Empty(GeneratorHarness.Compile(Dialogs, new RegistrationGenerator()));
    }

    [Fact]
    public void TwoDialogsWithOneRoute_AreReported()
    {
        const string source = """
            using Keel.Attributes;
            using Keel.ViewModels;

            namespace Sample;

            [Dialog("confirm")]
            public class FirstDialog : DialogViewModel<bool>
            {
            }

            [Dialog("confirm")]
            public class SecondDialog : DialogViewModel<bool>
            {
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());

        var reported = Assert.Single(diagnostics, diagnostic => diagnostic.Id == "KEEL052");
        Assert.Contains("confirm", GeneratorHarness.Message(reported));
    }

    [Fact]
    public void ADialogRouteOnAScreen_IsReported()
    {
        const string source = """
            using Keel.Attributes;
            using Keel.ViewModels;

            namespace Sample;

            [Dialog("confirm")]
            public class OrdersScreen : ViewModel
            {
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());

        var reported = Assert.Single(diagnostics, diagnostic => diagnostic.Id == "KEEL053");
        Assert.Contains("confirm", GeneratorHarness.Message(reported));
    }

    private const string Dialogs = """
        using System.Threading.Tasks;
        using Keel.Abstractions;
        using Keel.Attributes;
        using Keel.ViewModels;

        namespace Sample;

        [Dialog("custom")]
        public class CustomDialog : ViewModel, IDialogResultSource<bool>, IDialogResultSource
        {
            public Task<bool> Result => Task.FromResult(true);

            Task IDialogResultSource.Result => Result;

            Task<object?> IDialogResultSource.BoxedResult => Task.FromResult<object?>(true);
        }

        [Dialog("confirm-discard")]
        public class ConfirmDialog : DialogViewModel<bool>
        {
        }

        [Dialog("name")]
        public class NameDialog : DialogViewModel<string>
        {
        }

        public class DialogWithoutRoute : DialogViewModel<int>
        {
        }
        """;
}
