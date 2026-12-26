namespace Mh4uAss.Core.Crypto;

/// <summary>
/// Blowfish cipher used by Monster Hunter 4 Ultimate save files.
/// The key and tables come from Athena's original MH4U-ASS source.
/// </summary>
public sealed class BlowfishCipher
{
    public const string SaveKey = "blowfish key iorajegqmrna4itjeangmb agmwgtobjteowhv9mope";

    private readonly uint[] _p = new uint[18];
    private readonly uint[][] _s = [new uint[256], new uint[256], new uint[256], new uint[256]];

    public BlowfishCipher(string keyText)
    {
        var key = new byte[keyText.Length];
        for (int i = 0; i < key.Length; i++)
            key[i] = (byte)keyText[i];
        SetKey(key);
    }

    public byte[] Decrypt(byte[] source) => Transform(source, decrypt: true);

    public byte[] Encrypt(byte[] source) => Transform(source, decrypt: false);

    private byte[] Transform(byte[] source, bool decrypt)
    {
        var dest = (byte[])source.Clone();
        for (int i = 0; i + 7 < dest.Length; i += 8)
        {
            uint left = ReadUInt32(dest, i);
            uint right = ReadUInt32(dest, i + 4);
            if (decrypt)
                DecryptBlock(ref left, ref right);
            else
                EncryptBlock(ref left, ref right);
            WriteUInt32(dest, i, left);
            WriteUInt32(dest, i + 4, right);
        }
        return dest;
    }

    private void SetKey(byte[] key)
    {
        Array.Copy(BlowfishTables.InitialP, _p, 18);
        for (int i = 0; i < 4; i++)
            Array.Copy(BlowfishTables.InitialS[i], _s[i], 256);

        for (int i = 0, j = 0; i < 18; i++)
        {
            uint data = 0;
            for (int k = 0; k < 4; k++)
            {
                data = (data << 8) | key[j];
                j = (j + 1) % key.Length;
            }
            _p[i] = BlowfishTables.InitialP[i] ^ data;
        }

        uint left = 0, right = 0;
        for (int i = 0; i < 18; i += 2)
        {
            EncryptBlock(ref left, ref right);
            _p[i] = left;
            _p[i + 1] = right;
        }

        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 256; j += 2)
            {
                EncryptBlock(ref left, ref right);
                _s[i][j] = left;
                _s[i][j + 1] = right;
            }
        }
    }

    private void EncryptBlock(ref uint left, ref uint right)
    {
        for (int i = 0; i < 16; i++)
        {
            left ^= _p[i];
            right ^= Feistel(left);
            (left, right) = (right, left);
        }
        (left, right) = (right, left);
        right ^= _p[16];
        left ^= _p[17];
    }

    private void DecryptBlock(ref uint left, ref uint right)
    {
        for (int i = 0; i < 16; i++)
        {
            left ^= _p[17 - i];
            right ^= Feistel(left);
            (left, right) = (right, left);
        }
        (left, right) = (right, left);
        right ^= _p[1];
        left ^= _p[0];
    }

    private uint Feistel(uint x)
    {
        byte d = (byte)(x & 0xFF);
        x >>= 8;
        byte c = (byte)(x & 0xFF);
        x >>= 8;
        byte b = (byte)(x & 0xFF);
        x >>= 8;
        byte a = (byte)(x & 0xFF);
        uint y = _s[0][a] + _s[1][b];
        y ^= _s[2][c];
        y += _s[3][d];
        return y;
    }

    // Original C++/CLI stores Blowfish words little-endian via a byte overlay.
    private static uint ReadUInt32(byte[] data, int offset) =>
        (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24));

    private static void WriteUInt32(byte[] data, int offset, uint value)
    {
        data[offset] = (byte)(value & 0xFF);
        data[offset + 1] = (byte)((value >> 8) & 0xFF);
        data[offset + 2] = (byte)((value >> 16) & 0xFF);
        data[offset + 3] = (byte)((value >> 24) & 0xFF);
    }
}
