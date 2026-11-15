using Keel.Abstractions;
using Keel.Attributes;

namespace Keel.Tests;

public partial class AccessibleNamesTests
{
    [Fact]
    public void TheViewModel_AnswersForTheAnnotatedMembers()
    {
        var form = new Form();

        Assert.Equal("Order number", ((IAccessibleNames)form).NameFor(nameof(Form.Number)));
        Assert.Null(((IAccessibleNames)form).NameFor(nameof(Form.Comment)));
        Assert.Null(((IAccessibleNames)form).NameFor("NothingLikeThis"));
    }

    public partial class Form
    {
        [Accessible("Order number")]
        public string? Number { get; set; }

        public string? Comment { get; set; }
    }
}
