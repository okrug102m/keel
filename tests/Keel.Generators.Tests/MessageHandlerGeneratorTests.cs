using Xunit;

namespace Keel.Generators.Tests;

public class MessageHandlerGeneratorTests
{
    [Fact]
    public void SynchronousHandler_IsSubscribedWeaklyToTheScreen()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public sealed record Signal;

            public sealed partial class Listener
            {
                [MessageHandler]
                private void OnSignal(Signal message)
                {
                }
            }
            """;

        var text = GeneratorHarness.Generate(source, new MessageHandlerGenerator());

        Assert.Contains("global::Keel.Abstractions.IMessageHandlerHost", text);
        Assert.Contains("screen.Subscribe<global::Sample.Signal>(OnSignal)", text);
    }

    [Fact]
    public void ApplicationHandler_UsesTheApplicationChannel()
    {
        const string source = """
            using Keel.Abstractions;
            using Keel.Attributes;
            using Keel.Models;

            namespace Sample;

            public sealed record Signal;

            public sealed partial class Listener
            {
                [MessageHandler(Scope = MessageScope.Application)]
                private void OnSignal(Signal message)
                {
                }
            }
            """;

        var text = GeneratorHarness.Generate(source, new MessageHandlerGenerator());

        Assert.Contains("application.Subscribe<global::Sample.Signal>(OnSignal)", text);
    }

    [Fact]
    public void AsynchronousHandler_IsStrong()
    {
        const string source = """
            using System.Threading;
            using System.Threading.Tasks;
            using Keel.Attributes;

            namespace Sample;

            public sealed record Signal;

            public sealed partial class Listener
            {
                [MessageHandler]
                private Task OnSignal(Signal message, CancellationToken cancellationToken) => Task.CompletedTask;
            }
            """;

        var text = GeneratorHarness.Generate(source, new MessageHandlerGenerator());

        Assert.Contains("Weak = false", text);
        Assert.Contains("(message, token) => OnSignal(message, token)", text);
    }

    [Fact]
    public void GeneratedSubscriptions_Compile()
    {
        const string source = """
            using System.Threading;
            using System.Threading.Tasks;
            using Keel.Attributes;

            namespace Sample;

            public sealed record Signal;

            public sealed partial class Listener
            {
                [MessageHandler]
                private void OnSignal(Signal message)
                {
                }

                [MessageHandler(DispatchToUi = true)]
                private Task OnSignalAsync(Signal message, CancellationToken cancellationToken) => Task.CompletedTask;
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new MessageHandlerGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void WrongSignature_ReportsKeel016()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public sealed record Signal;

            public sealed partial class Listener
            {
                [MessageHandler]
                private int OnSignal(Signal message) => 0;
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new MessageHandlerGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL016");
    }

    [Fact]
    public void WeakAsynchronousHandler_ReportsKeel017()
    {
        const string source = """
            using System.Threading.Tasks;
            using Keel.Attributes;

            namespace Sample;

            public sealed record Signal;

            public sealed partial class Listener
            {
                [MessageHandler(Weak = true)]
                private Task OnSignal(Signal message) => Task.CompletedTask;
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new MessageHandlerGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL017");
    }
}
