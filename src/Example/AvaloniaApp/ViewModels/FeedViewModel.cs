using System.Diagnostics.CodeAnalysis;
using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.Collections;
using Keel.Models;
using Keel.Services;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Feed screen: pages arrive one at a time, the search cancels the previous run and the selection is counted
/// without a subscription of its own. Every part is a piece of the framework doing the routine.
/// </summary>
[View(typeof(FeedView))]
[Route("feed")]
[SuppressMessage(
  "Design",
  "CA1001:Types that own disposable fields should be disposable",
  Justification = "The screen releases the operation in OnDestroy; its lifetime is the screen scope of the container.")]
public partial class FeedViewModel : ViewModel
{
    private static readonly string[] Subjects =
    [
        "Счёт за март", "Договор аренды", "Список задач", "Макет главной", "Отзыв клиента",
        "План спринта", "Релиз 4.0", "Смета ремонта", "Билеты в Казань", "Рецепт борща",
        "Чек-лист переезда", "Протокол встречи", "Курс валют", "График дежурств", "Заметки по книге",
        "Черновик письма", "Фотоотчёт", "Каталог дисков", "План отпуска", "Схема зала",
    ];

    private readonly LatestOperation _search = new();
    private readonly AsyncState<string> _summary;
    private readonly PagedSource<FeedRow> _source;
    private readonly List<FeedRow> _loaded = [];

    /// <summary>Creates the screen with its source, its summary and the empty search.</summary>
    public FeedViewModel()
    {
        _summary = new AsyncState<string>(errorText: exception => $"Сводка недоступна: {exception.Message}");
        _source = new PagedSource<FeedRow>(LoadPageAsync, pageSize: 5);
        _source.PropertyChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(HasMore));
            OnPropertyChanged(nameof(IsLoading));
            OnPropertyChanged(nameof(IsEmpty));
        };

        Status = "Прокрутите вниз и нажмите «Показать ещё» — страница придёт из источника.";
    }

    /// <summary>Rows of the feed after the filter; the same instances the pages brought.</summary>
    public ObservableRangeCollection<FeedRow> Rows { get; } = [];

    /// <summary>Summary of the feed: busy, error and the last value in one object.</summary>
    public AsyncState<string> Summary => _summary;

    /// <summary>Whether the source has another page.</summary>
    public bool HasMore => _source.HasMore;

    /// <summary>Whether a page is on its way.</summary>
    public bool IsLoading => _source.IsLoading;

    /// <summary>Whether the list is worth showing a placeholder instead.</summary>
    [DependsOn(nameof(Rows))]
    public bool IsEmpty => Rows.Count == 0 && !IsLoading;

    /// <summary>
    /// Counted over the rows: the collection reports a change of an item, so the number follows a checkbox
    /// without a subscription in this class.
    /// </summary>
    [DependsOn(nameof(Rows))]
    public int SelectedCount => Rows.Count(row => row.IsSelected);

    /// <summary>Whether at least one row is selected; the clear command follows it.</summary>
    [DependsOn(nameof(Rows))]
    private bool HasSelection => SelectedCount > 0;

    /// <summary>Search text; the previous run is cancelled as soon as it changes.</summary>
    [Observable]
    public partial string? Query { get; set; }

    /// <summary>Line under the list.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Asks for the next page of the source.</summary>
    [Command]
    private async Task LoadMoreAsync(CancellationToken cancellationToken)
    {
        await _source.LoadMoreAsync(cancellationToken).ConfigureAwait(true);
        Filter();

        Status = $"Загружено {Rows.Count} из {_loaded.Count}; ещё есть: {(HasMore ? "да" : "нет")}.";
    }

    /// <summary>Starts the feed over.</summary>
    [Command]
    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        await _source.RefreshAsync(cancellationToken).ConfigureAwait(true);
        Filter();

        Status = "Лента перечитана с первой страницы.";
    }

    /// <summary>Marks every row at once: one notification for the whole loop instead of one per row.</summary>
    [Command]
    private void SelectAll()
    {
        using (Rows.Batch())
        {
            foreach (var row in Rows)
            {
                row.IsSelected = true;
            }
        }
    }

    /// <summary>Clears the selection; disabled while nothing is selected.</summary>
    [Command(CanExecute = nameof(HasSelection))]
    private void ClearSelection()
    {
        using (Rows.Batch())
        {
            foreach (var row in Rows)
            {
                row.IsSelected = false;
            }
        }
    }

    /// <summary>
    /// Reads the summary: the state owns busy, the error and the last good value, so the panel needs no extra
    /// members of its own.
    /// </summary>
    [Command]
    private async Task RefreshSummaryAsync(CancellationToken cancellationToken)
    {
        _ = await _summary.RunAsync(
          async token =>
          {
              await Task.Delay(600, token).ConfigureAwait(true);

              return $"{Rows.Count} строк, выбрано {SelectedCount}";
          },
          cancellationToken).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public override void OnDestroy()
    {
        base.OnDestroy();
        _search.Dispose();
    }

    /// <summary>Debounced search: a new value cancels the run that is still waiting.</summary>
    partial void OnQueryChanged(string? value) => _search.Run(SearchAsync);

    private async Task SearchAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(250, cancellationToken).ConfigureAwait(true);
        Filter();
    }

    private void Filter()
    {
        var query = Query?.Trim();

        var rows = string.IsNullOrEmpty(query)
          ? _loaded
          : _loaded.Where(row => row.Title.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

        // SyncBy переиспользует экземпляры: выбор переживает и фильтр, и новую страницу.
        Rows.SyncBy(rows, row => row.Id);

        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(SelectedCount));
    }

    private async Task<IReadOnlyList<FeedRow>> LoadPageAsync(int offset, int size, CancellationToken cancellationToken)
    {
        await Task.Delay(350, cancellationToken).ConfigureAwait(true);

        var page = new List<FeedRow>(size);

        for (var index = offset; index < offset + size && index < Subjects.Length; index++)
        {
            var row = new FeedRow(index + 1, Subjects[index], index % 3 == 0 ? "Аня" : "Борис");
            _loaded.Add(row);
            page.Add(row);
        }

        return page;
    }
}

/// <summary>One row of the feed: what it says and whether the user picked it.</summary>
public partial class FeedRow : BindableBase
{
    /// <summary>Creates a row.</summary>
    /// <param name="id">Identity the list uses to reuse the instance.</param>
    /// <param name="title">Main line.</param>
    /// <param name="from">Who sent it.</param>
    public FeedRow(int id, string title, string from)
    {
        Id = id;
        Title = title;
        From = from;
    }

    /// <summary>Identity of the row; <c>SyncBy</c> keeps the instance that already has it.</summary>
    public int Id { get; }

    /// <summary>Main line of the row.</summary>
    public string Title { get; }

    /// <summary>Who sent it.</summary>
    public string From { get; }

    /// <summary>Whether the user picked the row; the screen counts these.</summary>
    [Observable]
    public partial bool IsSelected { get; set; }
}
