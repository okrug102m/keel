using System.Globalization;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

public class PlatformLayerTests
{
    [Fact]
    public void InverseBoolConverter_Negates()
    {
        var converter = new InverseBoolConverter();

        Assert.False((bool)converter.Convert(true, typeof(bool), null, CultureInfo.InvariantCulture)!);
        Assert.True((bool)converter.Convert(false, typeof(bool), null, CultureInfo.InvariantCulture)!);
    }

    [Fact]
    public void NullToBoolConverter_InvertsWithTheParameter()
    {
        var converter = new NullToBoolConverter();

        Assert.True((bool)converter.Convert(null, typeof(bool), null, CultureInfo.InvariantCulture)!);
        Assert.False((bool)converter.Convert("x", typeof(bool), null, CultureInfo.InvariantCulture)!);
        Assert.True((bool)converter.Convert("x", typeof(bool), "Invert", CultureInfo.InvariantCulture)!);
    }

    [Fact]
    public void StringEmptyToBoolConverter_DetectsEmptyText()
    {
        var converter = new StringEmptyToBoolConverter();

        Assert.True((bool)converter.Convert("  ", typeof(bool), null, CultureInfo.InvariantCulture)!);
        Assert.False((bool)converter.Convert("x", typeof(bool), null, CultureInfo.InvariantCulture)!);
    }

    [Fact]
    public void EnumToBoolConverter_ComparesByName()
    {
        var converter = new EnumToBoolConverter();

        Assert.True((bool)converter.Convert(DayOfWeek.Monday, typeof(bool), "Monday", CultureInfo.InvariantCulture)!);
        Assert.False((bool)converter.Convert(DayOfWeek.Monday, typeof(bool), "Tuesday", CultureInfo.InvariantCulture)!);
    }

    [Fact]
    public void CompareConverter_ReadsTheOperatorFromTheParameter()
    {
        var converter = new CompareConverter();

        Assert.True((bool)converter.Convert(7, typeof(bool), ">=5", CultureInfo.InvariantCulture)!);
        Assert.False((bool)converter.Convert(3, typeof(bool), ">=5", CultureInfo.InvariantCulture)!);
        Assert.True((bool)converter.Convert(3, typeof(bool), "<5", CultureInfo.InvariantCulture)!);
    }

    [Fact]
    public void ByteSizeConverter_AcceptsIntAndLong()
    {
        var converter = new ByteSizeConverter();

        Assert.Equal("1.5 KB", converter.Convert(1536, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal("1.5 KB", converter.Convert(1536L, typeof(string), null, CultureInfo.InvariantCulture));
        Assert.Equal("512 B", converter.Convert(512, typeof(string), "0", CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ViewFactory_ResolvesFromTheTableThenFallsBack() => AvaloniaTestHost.Run(() =>
    {
        var provider = new ServiceCollection().BuildServiceProvider();
        var factory = new ViewFactory(provider, TestViewTable.Instance);

        Assert.Equal(typeof(ConventionView), factory.ResolveViewType(typeof(ConventionViewModel)));
        Assert.IsType<ConventionView>(factory.Create(new ConventionViewModel()));
        Assert.IsType<FallbackView>(factory.Create(new WithoutView()));
    });

    [Fact]
    public void FallbackView_NamesTheMissingViewInTheCurrentLanguage()
    {
        var culture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo("ru");

            var view = new FallbackView(typeof(WithoutView));

            Assert.Equal("Нет вида для Keel.Avalonia.Tests.WithoutView.", view.Content);
        }
        finally
        {
            CultureInfo.CurrentUICulture = culture;
        }
    }

    [Fact]
    public void ViewDataTemplate_CreatesTheViewThroughTheContainer() => AvaloniaTestHost.Run(() =>
    {
        var services = new ServiceCollection();
        services.AddSingleton(new ViewDependency("from container"));
        using var provider = services.BuildServiceProvider();

        var template = new ViewDataTemplate(
          new ViewFactory(provider, TestViewTable.Instance),
          typeof(NeedsServiceViewModel),
          typeof(NeedsServiceView));

        var view = Assert.IsType<NeedsServiceView>(template.Build(new NeedsServiceViewModel()));

        Assert.Equal("from container", view.Dependency.Value);
    });

    [Fact]
    public void ViewDataTemplate_RejectsATypeThatIsNotAControl()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        Assert.Throws<ArgumentException>(
          () => new ViewDataTemplate(new ViewFactory(provider), typeof(NeedsServiceViewModel), typeof(object)));
    }

    [Fact]
    public void EnterKeyCommand_RunsOnEnter() => AvaloniaTestHost.Run(() =>
    {
        var command = new ProbeCommand();
        var box = new TextBox { Text = "query" };
        EnterKeyCommand.SetCommand(box, command);

        box.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });

        Assert.Equal("query", command.LastParameter);
    });

    [Fact]
    public void EventToCommand_RunsTheCommand() => AvaloniaTestHost.Run(() =>
    {
        var command = new ProbeCommand();
        var control = new PingControl();
        EventToCommand.SetEvent(control, nameof(PingControl.Ping));
        EventToCommand.SetCommand(control, command);

        control.RaisePing();

        Assert.Equal(1, command.Executions);
    });

    [Fact]
    public void When_AppliesAndRemovesTheStyle() => AvaloniaTestHost.Run(() =>
    {
        var style = new Style();
        var border = new Border();
        When.SetStyle(border, style);

        When.SetCondition(border, true);
        Assert.Contains(style, border.Styles);

        When.SetCondition(border, false);
        Assert.DoesNotContain(style, border.Styles);
    });

    [Fact]
    public void DataTrigger_AppliesTheStyleOnMatch() => AvaloniaTestHost.Run(() =>
    {
        var style = new Style();
        var border = new Border();
        DataTrigger.SetStyle(border, style);
        DataTrigger.SetEqual(border, "Failed");

        DataTrigger.SetValue(border, "Failed");
        Assert.Contains(style, border.Styles);

        DataTrigger.SetValue(border, "Ok");
        Assert.DoesNotContain(style, border.Styles);
    });

    [Fact]
    public void MultiDataTrigger_NeedsEveryCondition() => AvaloniaTestHost.Run(() =>
    {
        var style = new Style();
        var border = new Border();
        MultiDataTrigger.SetStyle(border, style);

        MultiDataTrigger.SetFirst(border, true);
        MultiDataTrigger.SetSecond(border, false);
        Assert.DoesNotContain(style, border.Styles);

        MultiDataTrigger.SetSecond(border, true);
        Assert.Contains(style, border.Styles);
    });

    [Fact]
    public void PropertyTrigger_FollowsTheProperty() => AvaloniaTestHost.Run(() =>
    {
        var style = new Style();
        var border = new Border();
        PropertyTrigger.SetStyle(border, style);
        PropertyTrigger.SetProperty(border, nameof(Border.IsVisible));
        PropertyTrigger.SetEqual(border, true);

        border.IsVisible = true;
        Assert.Contains(style, border.Styles);

        border.IsVisible = false;
        Assert.DoesNotContain(style, border.Styles);
    });

    [Fact]
    public void Dispatcher_ReportsTheUiThread() => AvaloniaTestHost.Run(() =>
    {
        var dispatcher = new UiDispatcher();

        Assert.True(dispatcher.CheckAccess());
        Assert.True(dispatcher.IsOnUiThread);
    });

    /// <summary>Control with a plain CLR event, so the reflection wiring is tested directly.</summary>
    public sealed class PingControl : Control
    {
        public event EventHandler? Ping;

        public void RaisePing() => Ping?.Invoke(this, EventArgs.Empty);
    }

    public sealed class ProbeCommand : ICommand
    {
        public int Executions { get; private set; }

        public object? LastParameter { get; private set; }

        public event EventHandler? CanExecuteChanged;

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            Executions++;
            LastParameter = parameter;
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}

/// <summary>View model without <c>[View]</c>: resolved by the naming convention.</summary>
public sealed class ConventionViewModel;

/// <summary>View found by the convention for <see cref="ConventionViewModel"/>.</summary>
public sealed class ConventionView : ContentControl;

/// <summary>Type the convention cannot map.</summary>
public sealed class WithoutView;
