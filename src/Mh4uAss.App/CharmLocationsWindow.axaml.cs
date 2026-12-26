using Avalonia.Controls;
using Mh4uAss.Core;

namespace Mh4uAss.App;

public partial class CharmLocationsWindow : Window
{
    public CharmLocationsWindow() : this("")
    {
    }

    public CharmLocationsWindow(string charmName)
    {
        InitializeComponent();
        Title = charmName;
        Opened += async (_, _) =>
        {
            StatusText.Text = charmName;
            var datum = await Task.Run(() => CharmDatabase.FindCharmLocations(charmName));
            ResultsBox.Text = CharmDatabase.FormatCharmLocations(datum);
        };
    }
}
