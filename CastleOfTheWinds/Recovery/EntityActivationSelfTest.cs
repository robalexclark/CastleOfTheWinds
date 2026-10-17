using System.Buffers.Binary;
using System.Security.Cryptography;
using CastleOfTheWinds.Game;

namespace CastleOfTheWinds.Recovery;

public static class EntityActivationSelfTest
{
    public static void Run(NeImage[] games)
    {
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] species = [6, 7, 51];
        byte[] ranges = species.Select(s => EntityDataRecovery.ReadAwarenessRange(games[0], s)).ToArray();
        if (ranges.Any(r => r != 3)) throw new InvalidDataException("Fixed creatures' awareness ranges differ.");
        for (int i = 0; i < 8192; i++)
        {
            var entity = new byte[38]; entity[10] = (byte)i; entity[11] = (byte)((i >> 8) & 3); entity[24] = 255; entity[25] = 170;
            BinaryPrimitives.WriteUInt32LittleEndian(entity.AsSpan(14), 0x12345677u + (uint)(i % 3));
            int calls = 0;
            ushort Random(ushort bound) { if (bound != 2) throw new InvalidDataException("Activation RNG bound differs."); calls++; return (ushort)((i >> 12) & 1); }
            var activation = EntityActivationRules.Prepare(entity, ranges[i % 3], (ushort)((i >> 4) % 20), ((i >> 1) & 1) != 0,
                (byte)((i >> 2) & 4), new(11, 10), 0x12345678, Random);
            digest.AppendData(new byte[] { entity[10], (byte)(activation.Visible ? 1 : 0), (byte)calls, entity[24], entity[25], (byte)(activation.Due ? 1 : 0) });
            digest.AppendData(entity.AsSpan(14, 4));
        }
        string actual = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (actual != "923b21928b4ec481df82b816f6406812c46fee5ce2bf5b4378364428d77700d1")
            throw new InvalidDataException($"Creature activation prefix differs from native0874: {actual}.");
        for (int i = 0; i < 8192; i++)
        {
            var entity = new byte[66]; entity[10] = (byte)i; entity[18] = (byte)((i >> 8) % 9); int mask = (i * 73 >> 4) & 255;
            for (int j = 0; j < 8; j++) entity[35 + j * 4] = (byte)((mask >> j) & 1);
            digest.AppendData(new byte[] { (byte)(EntityActivationRules.HasSpecialAttack(entity, ((i >> 3) & 1) != 0) ? 1 : 0) });
        }
        string capability = Convert.ToHexStringLower(digest.GetHashAndReset());
        if (capability != "83f66fbe92198822f179b0d8d027591d0f1f54bf6462898387376bc4a5fde6e5")
            throw new InvalidDataException($"Creature capability scan differs from native1452: {capability}.");
        var templates = EntityDataRecovery.ReadTemplates(games[0]);
        if (species.Any(s => EntityActivationRules.HasSpecialAttack(templates[s], true))) throw new InvalidDataException("Fixed second-area creatures unexpectedly have special attacks.");
        Console.WriteLine("PASS creature capability: 8,192 native descriptor scans; fixed goblin, kobold and rat templates have no special attack route.");
        Console.WriteLine("PASS creature activation: 8,192 native visibility, wake RNG, remembered-player and strict clock-due cases with original species ranges.");
    }
}
