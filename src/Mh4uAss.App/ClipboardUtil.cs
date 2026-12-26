using Avalonia.Controls;
using Avalonia.Input.Platform;

namespace Mh4uAss.App;

public static class ClipboardUtil
{
    public static async Task CopyAsync(Control owner, string text)
    {
        var clipboard = TopLevel.GetTopLevel(owner)?.Clipboard;
        if (clipboard is not null)
            await clipboard.SetTextAsync(text);
    }
}
