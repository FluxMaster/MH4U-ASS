using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Mh4uAss.Core;

namespace Mh4uAss.App;

public partial class FindWindow : Window
{
    public event EventHandler? TextFound;

    public int Index { get; private set; } = -1;
    public int Length { get; private set; }
    public string Query => FindBox.Text ?? "";

    public FindWindow()
    {
        InitializeComponent();
        Title = GameData.Strings.Get(StringId.Find);
        BtnFind.Content = GameData.Strings.Basic(StringId.FindNext);
        BtnClose.Content = GameData.Strings.Basic(StringId.Close);
        Opened += (_, _) => FindBox.Focus();
    }

    public void Search(string text, int selectionStart, int selectionLength)
    {
        if (string.IsNullOrEmpty(Query))
            return;
        int start = selectionStart + selectionLength;
        if (start >= text.Length)
            start = 0;
        Index = text.IndexOf(Query, start, StringComparison.CurrentCultureIgnoreCase);
        Length = Query.Length;
        TextFound?.Invoke(this, EventArgs.Empty);
    }

    private void OnFindNext(object? sender, RoutedEventArgs e) =>
        FindRequested?.Invoke(this, EventArgs.Empty);

    public event EventHandler? FindRequested;

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    private void OnFindKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            FindRequested?.Invoke(this, EventArgs.Empty);
        }
    }
}
