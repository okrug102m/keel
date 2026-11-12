using Xunit;

namespace Keel.Generators.Tests;

public class CommandGeneratorTests
{
    private const string Source = """
        using Keel.Attributes;

        namespace Sample;

        public partial class Screen : Keel.Models.BindableBase
        {
            [Command]
            private void React(string emoji) { }

            [Command]
            private void Accept(string text) { }

            [Command(CanExecute = nameof(CanPick))]
            private void Pick(string item) { }

            [Command]
            private void Choose(Item item) { }

            [Command]
            private async System.Threading.Tasks.Task LoadAsync(string path)
            {
                await System.Threading.Tasks.Task.Yield();
            }

            [Command]
            private void Scale(double factor) { }

            [Command(CanExecute = nameof(CanFit))]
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
        var diagnostics = GeneratorHarness.Compile(Source, new CommandGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void ReferenceParameter_IsGuardedBeforeTheCall()
    {
        var text = GeneratorHarness.Generate(Source, new CommandGenerator());

        Assert.Contains("parameter => { if (parameter is null) { return; } React(parameter); }", text);
        Assert.Contains("parameter => { if (parameter is null) { return; } Choose(parameter); }", text);
    }

    [Fact]
    public void ReferenceParameter_GuardAlsoCoversTheAsyncCommand()
    {
        var text = GeneratorHarness.Generate(Source, new CommandGenerator());

        Assert.Contains("if (parameter is null) { return global::System.Threading.Tasks.Task.CompletedTask; }", text);
        Assert.Contains("LoadAsync(parameter)", text);
    }

    [Fact]
    public void CanExecuteWithAReferenceParameter_IsNullSafe()
    {
        var text = GeneratorHarness.Generate(Source, new CommandGenerator());

        Assert.Contains("parameter => parameter is not null && CanPick(parameter)", text);
    }

    [Fact]
    public void ValueParameter_KeepsThePlainLambda()
    {
        var text = GeneratorHarness.Generate(Source, new CommandGenerator());

        Assert.Contains("parameter => Scale(parameter)", text);
        Assert.Contains("parameter => Fit(parameter)", text);
    }

    [Fact]
    public void Options_AreEmittedWithTheirKeelNames()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [Command(AllowConcurrent = true, RethrowOnTask = true, WithCancelCommand = true)]
                private async System.Threading.Tasks.Task RunAsync()
                {
                    await System.Threading.Tasks.Task.Yield();
                }
            }
            """;

        var text = GeneratorHarness.Generate(source, new CommandGenerator());

        Assert.Contains("AllowConcurrent = true", text);
        Assert.Contains("RethrowOnTask = true", text);
        Assert.Contains("RunCancelCommand", text);
    }
}
