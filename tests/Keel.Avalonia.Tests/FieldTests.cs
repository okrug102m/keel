using System.ComponentModel.DataAnnotations;
using Avalonia.Automation;
using Avalonia.Controls;
using Keel.Abstractions;
using Keel.Models;
using Keel.Testing;
using Keel.Views;

namespace Keel.Avalonia.Tests;

/// <summary>
/// One form row draws the caption, the editor and the message of the view model, so the screen does not repeat
/// the same three controls and the same copy of the error text.
/// </summary>
public class FieldTests
{
    [Fact]
    public void ShowsTheMessageOfItsMember() => AvaloniaTestHost.Run(() =>
    {
        var model = new FieldViewModel();
        var field = new Field
        {
            Member = nameof(FieldViewModel.Number),
            Label = "Number",
            Editor = new TextBox(),
            DataContext = model,
        };

        var window = AvaloniaTestHost.Show(field, 400, 300);

        model.Number = "ab";

        Assert.True(field.HasError);
        Assert.NotNull(field.Error);
        Assert.True(field.Children[2].IsVisible);

        model.Number = "ABC-1";

        Assert.False(field.HasError);
        Assert.Null(field.Error);
        Assert.False(field.Children[2].IsVisible);

        window.Close();
    });

    [Fact]
    public void FollowsTheDataContextItGets() => AvaloniaTestHost.Run(() =>
    {
        var first = new FieldViewModel { Number = "ab" };
        var second = new FieldViewModel { Number = "ABC-1" };
        var field = new Field { Member = nameof(FieldViewModel.Number), Editor = new TextBox(), DataContext = first };

        var window = AvaloniaTestHost.Show(field, 400, 300);

        Assert.True(field.HasError);

        field.DataContext = second;

        Assert.False(field.HasError);

        window.Close();
    });

    [Fact]
    public void Required_MarksTheCaption() => AvaloniaTestHost.Run(() =>
    {
        var field = new Field { Label = "Number", Required = true };

        Assert.Equal("Number *", ((TextBlock)field.Children[0]).Text);

        field.Required = false;

        Assert.Equal("Number", ((TextBlock)field.Children[0]).Text);
    });

    [Fact]
    public void FocusFirstInvalid_TakesTheFirstRowWithAMessage() => AvaloniaTestHost.Run(() =>
    {
        var model = new FieldViewModel { Number = "ab", Quantity = -5 };
        var first = new TextBox();
        var second = new TextBox();
        var panel = new StackPanel { DataContext = model };

        panel.Children.Add(new Field { Member = nameof(FieldViewModel.Number), Editor = first });
        panel.Children.Add(new Field { Member = nameof(FieldViewModel.Quantity), Editor = second });

        var window = AvaloniaTestHost.Show(panel, 400, 300);

        Assert.True(Field.FocusFirstInvalid(panel));
        Assert.True(first.IsFocused);

        window.Close();
    });

    [Fact]
    public void FocusFirstInvalid_LeavesAValidFormAlone() => AvaloniaTestHost.Run(() =>
    {
        var model = new FieldViewModel { Number = "ABC-1", Quantity = 5 };
        var editor = new TextBox();
        var panel = new StackPanel { DataContext = model };

        panel.Children.Add(new Field { Member = nameof(FieldViewModel.Number), Editor = editor });

        var window = AvaloniaTestHost.Show(panel, 400, 300);

        Assert.False(Field.FocusFirstInvalid(panel));
        Assert.False(editor.IsFocused);

        window.Close();
    });

    private static WeakReference FillAndRelease() => AvaloniaTestHost.Run(() =>
    {
        var field = new Field { Member = nameof(FieldViewModel.Number), Editor = new TextBox() };
        var window = AvaloniaTestHost.Show(field, 400, 300);
        var model = new FieldViewModel { Number = "ab" };

        field.DataContext = model;

        Assert.True(field.HasError);

        var reference = new WeakReference(model);

        field.DataContext = null;
        window.Close();

        return reference;
    });

    /// <summary>
    /// View model of the rows; the setters validate the way the generated ones do, so the test does not depend
    /// on the property generator of the core package.
    /// </summary>
    [Fact]
    public void ANamedMember_IsWhatTheScreenReaderAnnounces()
    {
        var (name, help, labeled) = AvaloniaTestHost.Run(() =>
        {
            var field = new Field { Member = nameof(NamedViewModel.Number), Label = "Number", Editor = new TextBox() };
            var window = AvaloniaTestHost.Show(field, 400, 300);
            var model = new NamedViewModel();

            field.DataContext = model;
            model.Number = "ab";

            var announced = (AutomationProperties.GetName(field), AutomationProperties.GetHelpText(field));
            var labeledBy = AutomationProperties.GetLabeledBy(field);

            window.Close();

            return (announced.Item1, announced.Item2, labeledBy);
        });

        Assert.Equal("Order number", name);
        Assert.NotNull(help);
        Assert.NotNull(labeled);
    }

    [Fact]
    public void AViewModelWithoutNames_ShowsTheCaptionToTheScreenReader()
    {
        var name = AvaloniaTestHost.Run(() =>
        {
            var field = new Field { Member = nameof(FieldViewModel.Number), Label = "Number", Editor = new TextBox() };
            var window = AvaloniaTestHost.Show(field, 400, 300);

            field.DataContext = new FieldViewModel();

            var announced = AutomationProperties.GetName(field);

            window.Close();

            return announced;
        });

        Assert.Equal("Number", name);
    }

    [Fact]
    public void ADetachedRow_LetsGoOfItsViewModel()
    {
        var reference = FillAndRelease();

        WeakReferenceAssert.AssertCollected(reference, "after the row left the tree");
    }

    public sealed class NamedViewModel : FieldViewModel, IAccessibleNames
    {
        /// <inheritdoc />
        public string? NameFor(string member) => member == nameof(Number) ? "Order number" : null;
    }

    public class FieldViewModel : ValidatableBase
    {
        private string? _number;
        private int _quantity;

        [Required]
        [StringLength(20, MinimumLength = 3)]
        public string? Number
        {
            get => _number;
            set
            {
                if (SetProperty(ref _number, value))
                {
                    ValidateProperty(value, nameof(Number));
                }
            }
        }

        [Range(1, 100)]
        public int Quantity
        {
            get => _quantity;
            set
            {
                if (SetProperty(ref _quantity, value))
                {
                    ValidateProperty(value, nameof(Quantity));
                }
            }
        }
    }
}
