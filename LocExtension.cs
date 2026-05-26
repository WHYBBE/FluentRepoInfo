using System.Windows.Data;
using FluentRepoInfo.Services;

namespace FluentRepoInfo;

public class LocExtension : System.Windows.Data.Binding
{
    public LocExtension(string key) : base($"[{key}]")
    {
        Source = Loc.Instance;
        Mode = BindingMode.OneWay;
        UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
    }
}
