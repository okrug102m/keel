using Keel.Attributes;
using Keel.Models;

namespace WpfApp.Models;

public partial class TestData : BindableBase
{
    [Observable]
    public partial double ProgressValue { get; set; }

    [Observable]
    public partial double ProgressValueSecond { get; set; }

    [Observable]
    public partial bool IsActive { get; set; }
}
