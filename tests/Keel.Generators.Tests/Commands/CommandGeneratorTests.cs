using Xunit;

namespace Keel.Generators.Tests;

public class CommandGeneratorTests
{
    private const string Source = """

        namespace Sample;

        public partial class Screen : Keel.Models.Common.BindableBase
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
    public void CommandGetter_ActivatesDependentSources()
    {
        var text = GeneratorHarness.Generate(Source, new CommandGenerator());

        Assert.Contains("EnsureDependentSources();", text);
    }

    [Fact]
    public void CommandGetter_ActivatesSourcesBeforeTheCommandIsCreated()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                [Command]
                private void Run() { }
            }
            """;

        var text = GeneratorHarness.Generate(source, new CommandGenerator());
        var activation = text.IndexOf("EnsureDependentSources();", StringComparison.Ordinal);
        var creation = text.IndexOf("return _runCommand ??=", StringComparison.Ordinal);

        Assert.True(activation >= 0 && creation > activation, text);
    }

    [Fact]
    public void CommandWithRequiresValid_StillActivatesSources()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase, System.ComponentModel.INotifyDataErrorInfo
            {
                [Command(RequiresValid = true)]
                private void Save() { }

                public bool HasErrors => false;

                public event System.EventHandler<System.ComponentModel.DataErrorsChangedEventArgs>? ErrorsChanged;

                public System.Collections.IEnumerable GetErrors(string? propertyName) => [];
            }
            """;

        var text = GeneratorHarness.Generate(source, new CommandGenerator());

        Assert.Contains("EnsureDependentSources();", text);
        Assert.Contains("return _saveCommand ??= CreateSaveCommand();", text);
    }

    [Fact]
    public void CommandOnATypeWithoutNotifications_DoesNotActivateSources()
    {
        const string source = """

            namespace Sample;

            public partial class Plain
            {
                [Command]
                private void Run() { }
            }
            """;

        var text = GeneratorHarness.Generate(source, new CommandGenerator());

        Assert.DoesNotContain("EnsureDependentSources", text);
        Assert.Empty(GeneratorHarness.Compile(source, new CommandGenerator()));
    }

    [Fact]
    public void Options_AreEmittedWithTheirKeelNames()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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

    [Theory]
    [InlineData("WithCancelCommand")]
    [InlineData("AllowConcurrent")]
    [InlineData("RethrowOnTask")]
    public void AsyncOptionOnASynchronousCommand_ReportsKeel019(string option)
    {
        var source = $$"""
            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                [Command({{option}} = true)]
                private void Run() { }
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new CommandGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL019");
        Assert.Contains(option, GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
    }

    [Fact]
    public void CommandReturningATaskResult_IsSupported()
    {
        const string source = """
            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                [Command]
                private async System.Threading.Tasks.Task<int> CountAsync()
                {
                    await System.Threading.Tasks.Task.Yield();
                    return 1;
                }
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new CommandGenerator());
        var text = GeneratorHarness.Generate(source, new CommandGenerator());

        Assert.Empty(diagnostics);
        Assert.Contains("await CountAsync()", text);
    }

    [Fact]
    public void StaticOwner_ReportsKeel007()
    {
        const string source = """

            namespace Sample;

            public static partial class Screen
            {
                [Command]
                private static void Save() { }
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new CommandGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL007");
    }

    [Fact]
    public void NestedTypeWithANonPartialOuter_ReportsKeel009()
    {
        const string source = """

            namespace Sample;

            public class Outer
            {
                public partial class Screen : Keel.Models.Common.BindableBase
                {
                    [Command]
                    private void Save() { }
                }
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new CommandGenerator());
        var message = GeneratorHarness.Message(diagnostics.Single(diagnostic => diagnostic.Id == "KEEL009"));

        Assert.Contains("Outer", message, StringComparison.Ordinal);
    }

    [Fact]
    public void SaveAndSaveAsync_ReportOneCommandNameCollision()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                [Command]
                private void Save() { }

                [Command]
                private System.Threading.Tasks.Task SaveAsync() => System.Threading.Tasks.Task.CompletedTask;

                [Command]
                private void Delete() { }
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new CommandGenerator());

        Assert.Single(diagnostics, diagnostic => diagnostic.Id == "KEEL020");
        Assert.Contains(
          "DeleteCommand",
          GeneratorHarness.Generate(source, new CommandGenerator()),
          StringComparison.Ordinal);
    }
}
