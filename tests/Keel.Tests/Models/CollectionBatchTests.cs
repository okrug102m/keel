namespace Keel.Tests;

/// <summary>
/// A bulk update of rows raises one item change instead of one per row, so a dependent member recomputes once
/// instead of once per row.
/// </summary>
public class CollectionBatchTests
{
    [Fact]
    public void Batch_RaisesOneNotificationForTheWholeLoop()
    {
        var viewModel = new ContactRowsViewModel();
        viewModel.Rows.Add(new ContactRow());
        viewModel.Rows.Add(new ContactRow());
        var raised = Notify(viewModel);

        using (viewModel.Rows.Batch())
        {
            foreach (var row in viewModel.Rows)
            {
                row.IsSelected = true;
            }

            Assert.Equal(0, raised());
        }

        Assert.Equal(1, raised());
        Assert.Equal(2, viewModel.SelectedCount);
    }

    [Fact]
    public void NestedBatches_RaiseOnce()
    {
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        var raised = Notify(viewModel);

        using (viewModel.Rows.Batch())
        {
            using (viewModel.Rows.Batch())
            {
                row.IsSelected = true;
            }

            Assert.Equal(0, raised());
        }

        Assert.Equal(1, raised());
    }

    [Fact]
    public void Batch_WithoutItemChanges_RaisesNothing()
    {
        var viewModel = new ContactRowsViewModel();
        viewModel.Rows.Add(new ContactRow());
        var raised = Notify(viewModel);

        using (viewModel.Rows.Batch())
        {
            _ = viewModel.SelectedCount;
        }

        Assert.Equal(0, raised());
    }

    [Fact]
    public void Batch_DoesNotDeferTheStructure()
    {
        var viewModel = new ContactRowsViewModel();
        var structureChanges = 0;
        viewModel.Rows.CollectionChanged += (_, _) => structureChanges++;

        using (viewModel.Rows.Batch())
        {
            viewModel.Rows.Add(new ContactRow { IsSelected = true });
        }

        // The view sees the composition at once; only the state changes of the rows are deferred.
        Assert.Equal(1, structureChanges);
        Assert.Equal(1, viewModel.SelectedCount);
    }

    [Fact]
    public void Batch_WithAnException_StillRaisesThePendingChange()
    {
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        var raised = Notify(viewModel);

        Assert.Throws<InvalidOperationException>(bulk);

        void bulk()
        {
            using (viewModel.Rows.Batch())
            {
                row.IsSelected = true;
                throw new InvalidOperationException("boom");
            }
        }

        Assert.Equal(1, raised());

        // The collection is not stuck in a batch: the next change is raised at once.
        row.Name = "after";
        Assert.Equal(2, raised());
    }

    [Fact]
    public void SecondDispose_DoesNothing()
    {
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        var raised = Notify(viewModel);
        var batch = viewModel.Rows.Batch();

        row.IsSelected = true;
        batch.Dispose();
        batch.Dispose();

        Assert.Equal(1, raised());
    }

    private static System.Func<int> Notify(ContactRowsViewModel viewModel)
    {
        var raised = 0;

        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ContactRowsViewModel.SelectedCount))
            {
                raised++;
            }
        };

        return () => raised;
    }
}
