namespace Mh4uAss.Core;

public static class SaveImport
{
    public static bool DataIsEncrypted(byte[] data)
    {
        if (data.Length < 0x110)
            return false;
        int zeros = 0;
        for (int i = 0; i < 0x100; i++)
        {
            if (data[i] == 0)
                zeros++;
        }
        return zeros < 50;
    }

    public static byte[] DecryptSaveData(byte[] data)
    {
        var cipher = new Crypto.BlowfishCipher(Crypto.BlowfishCipher.SaveKey);
        var decrypted = cipher.Decrypt(data);

        ushort key = GetShort(decrypted, 2);
        uint tempKey = key;
        for (int position = 4; position + 1 < decrypted.Length; position += 2)
        {
            if (tempKey == 0)
                tempKey = 1;
            tempKey *= 0xB0;
            tempKey %= 0xFF53;
            ushort value = GetShort(decrypted, position);
            value ^= (ushort)tempKey;
            decrypted[position] = (byte)(value & 0xFF);
            decrypted[position + 1] = (byte)(value >> 8);
        }

        return decrypted;
    }

    public static byte[] EncryptSaveData(byte[] decrypted)
    {
        var working = (byte[])decrypted.Clone();
        ushort key = GetShort(working, 2);
        uint tempKey = key;
        for (int position = 4; position + 1 < working.Length; position += 2)
        {
            if (tempKey == 0)
                tempKey = 1;
            tempKey *= 0xB0;
            tempKey %= 0xFF53;
            ushort value = GetShort(working, position);
            value ^= (ushort)tempKey;
            working[position] = (byte)(value & 0xFF);
            working[position + 1] = (byte)(value >> 8);
        }

        var cipher = new Crypto.BlowfishCipher(Crypto.BlowfishCipher.SaveKey);
        return cipher.Encrypt(working);
    }

    public static List<Charm> ExtractCharms(byte[] savedata)
    {
        var charms = new List<Charm>();
        int start, end;
        if (savedata.Length == 0x13E00)
        {
            start = 0x1746;
            end = 0xBB4E;
        }
        else if (savedata.Length == 0x13DF8)
        {
            start = 0x173E;
            end = 0xBB46;
        }
        else
        {
            return charms;
        }

        for (int i = start; i + 0x1C <= end && i + 19 < savedata.Length; i += 0x1C)
        {
            if (savedata[i] != 0x06)
                continue;

            var charm = new Charm(savedata[i + 1]);
            if (charm.NumSlots > 3)
                continue;

            int skill1Index = savedata[i + 12] + (savedata[i + 13] << 8);
            int skill1Value = savedata[i + 14] + (savedata[i + 15] << 8);
            if (skill1Value > 14 || skill1Index >= GameData.SaveDataAbilities.Count)
                continue;

            var ability1 = GameData.SaveDataAbilities[skill1Index];
            if (ability1 is null)
                continue;
            charm.Abilities.Add(new AbilityPair { Ability = ability1, Amount = skill1Value });

            int skill2Index = savedata[i + 16] + (savedata[i + 17] << 8);
            if (skill2Index > 0)
            {
                if (skill2Index == 1)
                    continue;
                short skill2Value = (short)(savedata[i + 18] + (savedata[i + 19] << 8));
                if (skill2Value > 14 || skill2Value < -10 || skill2Index >= GameData.SaveDataAbilities.Count)
                    continue;
                var ability2 = GameData.SaveDataAbilities[skill2Index];
                if (ability2 is null)
                    continue;
                charm.Abilities.Add(new AbilityPair { Ability = ability2, Amount = skill2Value });
            }

            if (CharmDatabase.CharmIsLegal(charm))
            {
                charm.Custom = true;
                charms.Add(charm);
            }
        }

        return charms;
    }

    public static List<Charm> LoadCharmsFromFile(string filename)
    {
        if (filename.EndsWith("mycharms.txt", StringComparison.OrdinalIgnoreCase))
            return CharmDatabase.LoadCharms(filename);

        byte[] raw = File.ReadAllBytes(filename);
        if (raw.Length % 8 != 0)
            return [];
        byte[] data = DataIsEncrypted(raw) ? DecryptSaveData(raw) : raw;
        return ExtractCharms(data);
    }

    public static List<Charm> SelectBest(List<Charm> charms)
    {
        foreach (var ability in GameData.Abilities)
            ability.Relevant = true;

        var selected = new bool[charms.Count];
        for (int i = 0; i < charms.Count; i++)
        {
            if (charms[i].Hacked)
                continue;
            selected[i] = true;
            for (int j = 0; j < i; j++)
            {
                if (!selected[j])
                    continue;
                if (charms[i].StrictlyBetterThan(charms[j]))
                    selected[j] = false;
                else if (charms[j].StrictlyBetterThan(charms[i]) || charms[i].SameAs(charms[j]))
                    selected[i] = false;
            }
        }

        var result = new List<Charm>();
        for (int i = 0; i < charms.Count; i++)
        {
            if (selected[i])
                result.Add(charms[i]);
        }
        return result;
    }

    private static ushort GetShort(byte[] data, int position) =>
        (ushort)(data[position] + (data[position + 1] << 8));
}
