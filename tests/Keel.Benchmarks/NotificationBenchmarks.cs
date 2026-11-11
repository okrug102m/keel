using System.ComponentModel;
using BenchmarkDotNet.Attributes;
using Keel.Models;

namespace Keel.Benchmarks;

/// <summary>
/// Cost of a property write: the setter, the change callback and the notification, which is the hot path of
/// every screen.
/// </summary>
[MemoryDiagnoser]
public class NotificationBenchmarks
{
    private readonly PlainModel _model = new();
    private readonly List<string?> _log = [];

    [GlobalSetup]
    public void Setup() => _model.PropertyChanged += OnPropertyChanged;

    [Benchmark]
    public void SetProperty() => _model.Value = (_model.Value + 1) % 1000;

    [Benchmark]
    public void SetPropertyTwiceWithSameValue()
    {
        _model.Value = 7;
        _model.Value = 7;
    }

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        _ = sender;
        _log.Add(args.PropertyName);
    }

    public sealed class PlainModel : BindableBase
    {
        private int _value;

        public int Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }
    }
}
