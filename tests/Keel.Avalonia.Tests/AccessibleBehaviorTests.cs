using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Keel.Abstractions;
using Keel.Behaviors;

namespace Keel.Avalonia.Tests;

public class AccessibleBehaviorTests
{
    [Fact]
    public void AFixedText_NamesTheControl()
    {
        var name = AvaloniaTestHost.Run(() =>
        {
            var button = new Button();

            Accessible.SetName(button, "Open the order");

            return AutomationProperties.GetName(button);
        });

        Assert.Equal("Open the order", name);
    }

    [Fact]
    public void AMember_NamesTheControlFromTheViewModel()
    {
        var name = AvaloniaTestHost.Run(() =>
        {
            var button = new Button { DataContext = new Screen() };

            Accessible.SetMember(button, nameof(Screen.Number));

            return AutomationProperties.GetName(button);
        });

        Assert.Equal("Order number", name);
    }

    [Fact]
    public void ANewDataContext_NamesTheControlAgain()
    {
        var names = AvaloniaTestHost.Run(() =>
        {
            var button = new Button { DataContext = new Screen() };

            Accessible.SetMember(button, nameof(Screen.Number));

            var before = AutomationProperties.GetName(button);

            button.DataContext = new Screen { NumberName = "Invoice number" };

            return (before, AutomationProperties.GetName(button));
        });

        Assert.Equal("Order number", names.before);
        Assert.Equal("Invoice number", names.Item2);
    }

    [Fact]
    public void AFixedTextWins_OverTheMember()
    {
        var name = AvaloniaTestHost.Run(() =>
        {
            var button = new Button { DataContext = new Screen() };

            Accessible.SetMember(button, nameof(Screen.Number));
            Accessible.SetName(button, "Fixed");

            return AutomationProperties.GetName(button);
        });

        Assert.Equal("Fixed", name);
    }

    [Fact]
    public void HelpAndRequired_ReachTheProperties()
    {
        var (help, required) = AvaloniaTestHost.Run(() =>
        {
            var button = new Button();

            Accessible.SetHelp(button, "Opens the order");
            Accessible.SetRequired(button, true);

            return (AutomationProperties.GetHelpText(button), AutomationProperties.GetIsRequiredForForm(button));
        });

        Assert.Equal("Opens the order", help);
        Assert.True(required);
    }

    [Fact]
    public void TheAutomationPeer_AnnouncesTheSameName()
    {
        var announced = AvaloniaTestHost.Run(() =>
        {
            var button = new Button { DataContext = new Screen() };
            var window = AvaloniaTestHost.Show(button, 400, 300);

            Accessible.SetMember(button, nameof(Screen.Number));

            var peer = ControlAutomationPeer.CreatePeerForElement(button);
            var name = peer?.GetName();

            window.Close();

            return name;
        });

        Assert.Equal("Order number", announced);
    }

    private sealed class Screen : IAccessibleNames
    {
        public string? Number { get; set; }

        public string? NumberName { get; set; } = "Order number";

        public string? NameFor(string member) => member == "Number" ? NumberName : null;
    }
}
