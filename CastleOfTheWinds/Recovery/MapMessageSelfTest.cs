using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class MapMessageSelfTest
{
    public static void Run(NeImage[] games)
    {
        uint seed = 0x12345678;
        uint Rand() => seed = unchecked(1664525 * seed + 1013904223);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var output = new byte[16];
        for (int test = 0; test < 4096; test++)
        {
            int kind = new[] { 8, 13, 14 }[test % 3]; var obj = new byte[8];
            BinaryPrimitives.WriteUInt16LittleEndian(obj.AsSpan(4), (ushort)((Rand() & 1023) | ((uint)kind << 10)));
            BinaryPrimitives.WriteUInt16LittleEndian(obj.AsSpan(6), (ushort)(Rand() & 1023));
            for (int visit = 0; visit < 2; visit++)
            {
                ushort? text = MapMessageRules.Visit(obj); obj.CopyTo(output, 0);
                output[8] = 3; output[9] = 7; output[10] = 1; output[11] = output[12] = 0; output[13] = text.HasValue ? (byte)1 : (byte)0;
                hash.AppendData(output.AsSpan(0, 14));
                if (text is ushort id) { BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(14), id); hash.AppendData(output.AsSpan(14, 2)); }
            }
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != "7726e6f433e13d866a37320fb7b364648d473decdc5ed2e0f23d38c685ceb9d2")
            throw new InvalidDataException("Persistent/first-visit map messages differ from native object, tile, repeat and emission state.");
        for (byte lowBits = 0; lowBits < 4; lowBits++)
        {
            byte[] obj = [0,0,0,0,0x80,(byte)(40|lowBits),0xd8,3], cell = [2,0xff,1];
            Require(MapMessageRules.Visit(obj)==0x3d8 && obj[5]>>2==10 && cell[1]==0xff,
                "One-shot message must be read before event cleanup.");
            StoryEventRules.Complete(obj, cell);
            Require(obj[4]==0x80 && obj[5]==lowBits && obj[6]==0 && obj[7]==0 && cell[0]==2 && cell[1]==0xfe && cell[2]==1,
                "One-shot cleanup lost retained object bits or changed unrelated tile fields.");
        }
        foreach (int kind in Enumerable.Range(0,64).Where(kind => kind is 0 or 11 or 12 or 14 or >=20))
        for (int lowBits=0;lowBits<4;lowBits++)
        {
            byte[] inert = [0,0,0,0,0xff,(byte)(kind*4|lowBits),0xff,0xff];
            byte[] original = inert.ToArray();
            Require(MapMessageRules.Visit(inert) is null && inert.SequenceEqual(original),
                "Native default event must preserve its uninterpreted text and packed fields.");
        }
        var unsupported = new byte[8]; unsupported[5] = 36; var before = unsupported.ToArray(); bool rejected = false;
        try { MapMessageRules.Visit(unsupported); } catch (ArgumentException) { rejected = true; }
        if (!rejected || !before.SequenceEqual(unsupported)) throw new InvalidDataException("Unsupported event changed map state.");
        if (OriginalTextRecovery.Read(games[0], 0x3d8) != "You see a badly neglected highway, and a trail leading into the mountains." ||
            OriginalTextRecovery.Read(games[0], 0x3dd) != "You look at the highway vanishing in the distance, and feel no need to continue.")
            throw new InvalidDataException("First-area message source changed.");
        Console.WriteLine("PASS episode-one map-message projection: 4,096 native events/8,192 visits match text, tile and object state; event14 shop state remains outside this comparison.");
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidDataException(message); }
}
