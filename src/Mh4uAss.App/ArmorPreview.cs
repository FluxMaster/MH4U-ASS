using Avalonia.Media.Imaging;
using Mh4uAss.Core;
using SkiaSharp;

namespace Mh4uAss.App;

/// <summary>
/// Composites the original Male/Female armor preview PNGs the same way PreviewImage.h did.
/// </summary>
public static class ArmorPreview
{
    public static Bitmap? Compose(IReadOnlyList<Armor?> armors, bool female)
    {
        string root = Path.Combine(GameData.DataRoot, "Images", female ? "Female" : "Male");
        string basePath = Path.Combine(root, "0.png");
        if (!File.Exists(basePath))
            return null;

        using var image = SKBitmap.Decode(basePath);
        if (image is null)
            return null;

        Merge(image, root, "Waist", Slot(armors, ArmorSlot.Waist), female, useMidAlphaOnly: true);
        Merge(image, root, "Body", Slot(armors, ArmorSlot.Body), female, useMidAlphaOnly: false);
        Merge(image, root, "Legs", Slot(armors, ArmorSlot.Legs), female, useMidAlphaOnly: false);
        Merge(image, root, "Head", Slot(armors, ArmorSlot.Head), female, useMidAlphaOnly: false);
        Merge(image, root, "Waist", Slot(armors, ArmorSlot.Waist), female, useMidAlphaOnly: false);
        Merge(image, root, "Arms", Slot(armors, ArmorSlot.Arms), female, useMidAlphaOnly: false);

        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        using var stream = new MemoryStream();
        data.SaveTo(stream);
        stream.Position = 0;
        return new Bitmap(stream);
    }

    public static Bitmap? ComposeSingle(Armor armor, bool female)
    {
        var armors = new Armor?[5];
        armors[(int)SlotOf(armor)] = armor;
        return Compose(armors, female);
    }

    private static ArmorSlot SlotOf(Armor armor)
    {
        for (int i = 0; i < 5; i++)
        {
            if (GameData.Armors[i].Contains(armor) || ExcavatedGear.Armor[i].Contains(armor))
                return (ArmorSlot)i;
        }
        return ArmorSlot.Head;
    }

    private static Armor? Slot(IReadOnlyList<Armor?> armors, ArmorSlot slot)
    {
        int index = (int)slot;
        return index < armors.Count ? armors[index] : null;
    }

    private static void Merge(SKBitmap target, string root, string folder, Armor? armor, bool female, bool useMidAlphaOnly)
    {
        if (armor is null)
            return;
        int index = female ? armor.FemaleImage : armor.MaleImage;
        if (index < 1)
            return;
        string path = Path.Combine(root, folder, index + ".png");
        if (!File.Exists(path))
            return;

        using var piece = SKBitmap.Decode(path);
        if (piece is null)
            return;

        int width = Math.Min(target.Width, piece.Width);
        int height = Math.Min(target.Height, piece.Height);
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                SKColor color = piece.GetPixel(x, y);
                if (color.Alpha == 0)
                    continue;
                if ((color.Alpha < 255) == useMidAlphaOnly)
                    target.SetPixel(x, y, color.WithAlpha(255));
            }
        }
    }
}
