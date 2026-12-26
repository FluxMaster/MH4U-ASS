using Mh4uAss.Core;

namespace Mh4uAss.Tests;

public class CharmImportTests
{
    private static readonly string DataRoot = Path.Combine(AppContext.BaseDirectory, "Data");

    public CharmImportTests()
    {
        if (!File.Exists(Path.Combine(DataRoot, "skills.txt")))
            GameData.Load(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "Data")));
        else
            GameData.Load(DataRoot);
        GameData.LoadLanguage("English");
    }

    [Fact]
    public void BlowfishRoundTripPreservesBytes()
    {
        var cipher = new Core.Crypto.BlowfishCipher(Core.Crypto.BlowfishCipher.SaveKey);
        var source = Enumerable.Range(0, 64).Select(i => (byte)(i * 3)).ToArray();
        var encrypted = cipher.Encrypt(source);
        var decrypted = cipher.Decrypt(encrypted);
        Assert.Equal(source, decrypted);
        Assert.NotEqual(source, encrypted);
    }

    [Fact]
    public void SaveEncryptionRoundTripPreservesPayload()
    {
        var plain = new byte[0x13E00];
        plain[2] = 0x34;
        plain[3] = 0x12;
        for (int i = 8; i < 64; i++)
            plain[i] = (byte)i;
        var encrypted = SaveImport.EncryptSaveData(plain);
        Assert.True(SaveImport.DataIsEncrypted(encrypted));
        var decrypted = SaveImport.DecryptSaveData(encrypted);
        Assert.Equal(plain[2], decrypted[2]);
        Assert.Equal(plain[3], decrypted[3]);
        Assert.Equal(plain[8], decrypted[8]);
        Assert.Equal(plain[63], decrypted[63]);
    }

    [Fact]
    public void CharmImportReadsLegalCharmsFromSyntheticSave()
    {
        var attack = GameData.Abilities.First(a => a.JapaneseName == "攻撃");
        int saveIndex = GameData.SaveDataAbilities.FindIndex(a => a == attack);
        Assert.True(saveIndex > 0);

        var charm = new Charm(1) { Custom = true };
        charm.Abilities.Add(new AbilityPair { Ability = attack, Amount = 3 });
        Assert.True(CharmDatabase.CharmIsLegal(charm));

        var save = new byte[0x13E00];
        int offset = 0x1746;
        save[offset] = 0x06;
        save[offset + 1] = 1;
        save[offset + 12] = (byte)(saveIndex & 0xFF);
        save[offset + 13] = (byte)(saveIndex >> 8);
        save[offset + 14] = 3;
        save[offset + 15] = 0;

        var extracted = SaveImport.ExtractCharms(save);
        Assert.Single(extracted);
        Assert.Equal(1, extracted[0].NumSlots);
        Assert.Equal(attack, extracted[0].Abilities[0].Ability);
        Assert.Equal(3, extracted[0].Abilities[0].Amount);

        string path = Path.Combine(Path.GetTempPath(), "mh4u-ass-test-save.bin");
        File.WriteAllBytes(path, SaveImport.EncryptSaveData(save));
        try
        {
            var fromFile = SaveImport.LoadCharmsFromFile(path);
            Assert.Single(fromFile);
            Assert.Equal(3, fromFile[0].Abilities[0].Amount);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void AutoGuardCharmIsTreatedAsLegal()
    {
        Assert.NotNull(GameData.AutoGuard);
        var charm = new Charm(0);
        charm.Abilities.Add(new AbilityPair { Ability = GameData.AutoGuard!, Amount = 10 });
        Assert.True(CharmDatabase.CharmIsLegal(charm));
    }
}
