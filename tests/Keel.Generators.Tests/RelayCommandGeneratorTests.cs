using Xunit;

namespace Keel.Generators.Tests;

public class RelayCommandGeneratorTests
{
    private const string Source = """
        using Keel.Attributes;

        namespace Sample;

        public partial class Screen : Keel.Models.BindableBase
        {
            [RelayCommand]
            private void React(string emoji) { }

            [RelayCommand]
            private void Accept(string text) { }

            [RelayCommand(CanExecute = nameof(CanPick))]
            private void Pick(string item) { }

            [RelayCommand]
            private void Choose(Item item) { }

            [RelayCommand]
            private async System.Threading.Tasks.Task LoadAsync(string path)
            {
                await System.Threading.Tasks.Task.Yield();
            }

            [RelayCommand]
            private void Scale(double factor) { }

            [RelayCommand(CanExecute = nameof(CanFit))]
            private void Fit(double factor) { }

            private static bool CanPick(string item) => item.Length > 0;

            private static bool CanFit(double factor) => factor > 0;

            public sealed class Item
            {
            }
        }
        """;

    [Fact]
    public void GeneratedCommands_CompileWithoutWarnings()
    {
        var diagnostics = GeneratorHarness.Compile(Source, new RelayCommandGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void ReferenceParameter_IsGuardedBeforeTheCall()
    {
        var text = GeneratorHarness.Generate(Source, new RelayCommandGenerator());

        Assert.Contains("parameter => { if (parameter is null) { return; } React(parameter); }", text);
        Assert.Contains("parameter => { if (parameter is null) { return; } Choose(parameter); }", text);
    }

    [Fact]
    public void ReferenceParameter_GuardAlsoCoversTheAsyncCommand()
    {
        var text = GeneratorHarness.Generate(Source, new RelayCommandGenerator());

        Assert.Contains("if (parameter is null) { return global::System.Threading.Tasks.Task.CompletedTask; }", text);
        Assert.Contains("LoadAsync(parameter)", text);
    }

    [Fact]
    public void CanExecuteWithAReferenceParameter_IsNullSafe()
    {
        var text = GeneratorHarness.Generate(Source, new RelayCommandGenerator());

        Assert.Contains("parameter => parameter is not null && CanPick(parameter)", text);
    }

    [Fact]
    public void ValueParameter_KeepsThePlainLambda()
    {
        var text = GeneratorHarness.Generate(Source, new RelayCommandGenerator());

        Assert.Contains("parameter => Scale(parameter)", text);
        Assert.Contains("parameter => Fit(parameter)", text);
    }
}
