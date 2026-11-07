using System;
using System.Collections.Generic;
using FragmentManager.Models;

namespace FragmentManager.Tests;

public class BindableBaseTests
{
    private sealed class Sample : BindableBase
    {
        private string? name;
        private int age;

        public Sample()
        {
            PropertyChanged += (_, args) => ChangedProperties.Add(args.PropertyName);
        }

        public List<string?> ChangedProperties { get; } = new List<string?>();

        public string? Name
        {
            get => name;
            set => SetProperty(ref name, value);
        }

        public bool SetAge(int value, Action? onChanged = null) => SetProperty(ref age, value, onChanged);
    }

    [Fact]
    public void SetProperty_WithNewValue_RaisesPropertyChangedWithCallerName()
    {
        var sample = new Sample();

        sample.Name = "new";

        Assert.Equal("new", sample.Name);
        Assert.Equal(new[] { nameof(Sample.Name) }, sample.ChangedProperties);
    }

    [Fact]
    public void SetProperty_WithSameValue_DoesNotRaise()
    {
        var sample = new Sample { Name = "same" };
        sample.ChangedProperties.Clear();

        sample.Name = "same";

        Assert.Empty(sample.ChangedProperties);
    }

    [Fact]
    public void SetProperty_WithOnChanged_InvokesItOnlyWhenValueChanges()
    {
        var sample = new Sample();
        var calls = 0;

        sample.SetAge(10, () => calls++);
        sample.SetAge(10, () => calls++);

        Assert.Equal(1, calls);
    }
}
