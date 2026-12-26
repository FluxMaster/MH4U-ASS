using Avalonia.Controls;
using Avalonia.Interactivity;
using Mh4uAss.Core;

namespace Mh4uAss.App;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        Title = GameData.Strings.Basic(StringId.About);
        VersionText.Text = GameData.Strings.Get(StringId.Version) + " 1.13b";
        BtnClose.Content = GameData.Strings.Basic(StringId.Close);
        string credit = GameData.Strings.Get(StringId.TranslationCredit);
        CreditText.Text = credit == "-" ? "" : credit;
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
