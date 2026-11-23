
namespace AvaloniaApp.Code;

/// <summary>
/// Snippets the demo shows next to its screens: the same features the neighbouring sections run, written the
/// way an application writes them.
/// </summary>
/// <remarks>
/// The text is not translated: it is code, and a keyword reads the same in either language. What the reader
/// sees around it — the title of a topic and its one-line explanation — comes from the text table.
/// </remarks>
public static class Snippets
{
    /// <summary>A method that becomes a command, with the optional parts of the attribute.</summary>
    public const string Commands = """
        [Command]
        private void Increment()
        {
            Counter++;
            Status = $"Counter: {Counter}";
        }

        [Command(CanExecute = nameof(CanReset))]
        private void Reset() => Counter = 0;

        [Command(WithCancelCommand = true)]
        private async Task SaveAsync(CancellationToken token)
        {
            await Task.Delay(1500, token);
            Counter += 10;
        }
        """;

    /// <summary>A command that is enabled only while the whole form is valid.</summary>
    public const string ValidCommand = """
        [Command(RequiresValid = true)]
        private void Submit() => Status = "Saved.";
        """;

    /// <summary>A generated property and the members that follow it.</summary>
    public const string Properties = """
        [Observable]
        public partial string? Query { get; set; }

        [DependsOn(nameof(Rows))]
        public int SelectedCount => Rows.Count(row => row.IsSelected);

        [DependsOn(nameof(Selected))]
        public bool HasNoSelection => Selected == null;
        """;

    /// <summary>A form: the rules are attributes, the messages come from the same plan.</summary>
    public const string FormModel = """
        public sealed partial class BookingForm : ValidatableBase
        {
            [Observable]
            [Required]
            [RegularExpression(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
            public partial string? Email { get; set; }
        }
        """;

    /// <summary>The markup of one field: the caption, the editor and the message of the member.</summary>
    public const string FormMarkup = """
        <keel:Field Label="Email" Member="Email" Required="True">
            <TextBox Text="{Binding Email}"
                     PlaceholderText="name@example.com" />
        </keel:Field>
        """;

    /// <summary>Pages, the search that cancels itself and the state of the last good value.</summary>
    public const string Paging = """
        private readonly LatestOperation _search = new();
        private readonly PagedSource<FeedRow> _source;

        public FeedViewModel()
        {
            _source = new PagedSource<FeedRow>(LoadPageAsync, pageSize: 5);
        }

        [Command]
        private Task LoadMoreAsync(CancellationToken token) =>
            _source.LoadMoreAsync(token);

        partial void OnQueryChanged(string? value) => _search.Run(SearchAsync);
        """;

    /// <summary>An overlay whose options are declared once, on the model.</summary>
    public const string Overlay = """
        [View(typeof(CallOverlayView))]
        [Overlay(Placement = OverlayPlacement.BottomRight,
                 Width = 260, Height = 150,
                 Draggable = true, TopMost = true)]
        public partial class CallOverlayViewModel : ViewModel
        {
            [Command]
            private void HangUp() => _overlays.Close(this);
        }
        """;

    /// <summary>Two panes that become one on a narrow place.</summary>
    public const string MasterDetail = """
        <keel:MasterDetail MasterWidth="300">
            <keel:MasterDetail.Master>
                <ListBox ItemsSource="{Binding Orders}"
                         SelectedItem="{Binding Selected}" />
            </keel:MasterDetail.Master>

            <keel:MasterDetail.Detail>
                <ContentControl Content="{Binding Selected}" />
            </keel:MasterDetail.Detail>
        </keel:MasterDetail>
        """;

    /// <summary>One markup for every size: the size class arrives from the application root.</summary>
    public const string Responsive = """
        <keel:ResponsiveContent>
            <keel:ResponsiveContent.CompactContent>
                <views:CompactScreen />
            </keel:ResponsiveContent.CompactContent>

            <keel:ResponsiveContent.WideContent>
                <views:WideScreen />
            </keel:ResponsiveContent.WideContent>
        </keel:ResponsiveContent>
        """;

    /// <summary>A screen that refuses to be left while its draft is dirty.</summary>
    public const string Guard = """
        public partial class DraftViewModel : ViewModel, INavigationGuard
        {
            [Observable]
            public partial bool IsDirty { get; set; }

            public Task<bool> CanLeaveAsync(CancellationToken token = default) =>
                Task.FromResult(!IsDirty);
        }

        // The stack does not move while the answer is negative.
        await area.BackAsync("draft");
        """;

    /// <summary>The channel of the screen and the question that waits for its answer.</summary>
    public const string Messaging = """
        [MessageHandler]
        private void OnPing(Ping message) => Add($"Ping at {message.At:HH:mm:ss}");

        [MessageHandler(Scope = MessageScope.Application)]
        private void OnNotice(Notice message) => Add(message.Text);

        await _bus.PublishAsync(new Notice("Hello"));
        var answer = await _bus.RequestAsync<Ask, string>(new Ask("How are you?"));
        """;

    /// <summary>A route declared on the screen: the table is written at compile time.</summary>
    public const string Routing = """
        [View(typeof(FeedView))]
        [Route("feed")]
        public partial class FeedViewModel : ViewModel
        {
        }

        // Routing works from the first build: nothing is reflected at run time.
        await navigation.NavigateToAsync("feed");
        """;

    /// <summary>The one root of a window and of a single view.</summary>
    public const string Root = """
        <views:ApplicationRoot Content="{Binding Current}"
                               Backdrop="{DynamicResource Scrim}" />
        """;
}
