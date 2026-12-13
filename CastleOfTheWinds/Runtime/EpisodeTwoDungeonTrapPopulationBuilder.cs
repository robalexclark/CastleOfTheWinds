using CastleOfTheWinds.Game;
using CastleOfTheWinds.Recovery;

namespace CastleOfTheWinds.Runtime;

internal static class EpisodeTwoDungeonTrapPopulationBuilder
{
    public static void Populate(NeImage image, byte[] data, ItemStore items,
        IDictionary<byte, byte[]> objects, IDictionary<byte, ushort> objectHandles, ref uint random)
    {
        ushort level = ItemStore.Word(data, 0x0096);
        ushort depth = level <= 24 ? ItemStore.Word(data, 0x3d98 + level * 36) : (ushort)0;
        if (image.Sha256 != "a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e" ||
            data.Length != 65536 || level is < 3 or > 24 ||
            level is >= 21 and <= 24 && (data[0x4fce] != 0 || depth != (level <= 22 ? 17 : 18)) ||
            ItemStore.Word(data, 0x0388) != Math.Min(64, 24 + level * 8) ||
            ItemStore.Word(data, 0x038a) != Math.Min(64, 24 + level * 8) ||
            level == 6 && !(depth == 9 && (
                data[0x4fce] == 0 ||
                ItemStore.Read32(data, 0x4f60) == 0xee87675e && random == 0xfa107452 &&
                items.NextHandle == 0x6186 && items.Records.Count == 185 &&
                items.LogicalStateSha256() == "f4cb0d4f05f69fc731ebe701685cd6a1500b0bcefcdd5242775b8ac400fe4604" &&
                Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(data.AsSpan(0, 0x6000))) ==
                    "9d68f8e18109a9c7cd29aebf13cbca4c75b43309155e3545b9127b660b035325" ||
                ItemStore.Read32(data, 0x4f60) == 0xee87675e && random == 0x81cc954a &&
                items.NextHandle == 0x61b4 && items.Records.Count == 149 &&
                items.LogicalStateSha256() == "f3ca1d569a305b4fc579e95e1c4fd1077532b83ff435083691ec2bae5645f7b7" ||
                ItemStore.Read32(data, 0x4f60) == 0xee87675e && random == 0xe9b24e43 &&
                items.NextHandle == 0x62b4 && items.Records.Count == 91 &&
                items.LogicalStateSha256() == "a6f463abad50c60c4d3dc33088a3cb4059fb8e1c88b28d19d76b1bf76c6f4506" ||
                ItemStore.Read32(data, 0x4f60) == 0xee891662 && random == 0x27bef0fb &&
                items.NextHandle == 0x6292 && items.Records.Count == 74 &&
                items.LogicalStateSha256() == "4d15933968adc8ef666579b3debcd590969d7d52ac9af04c3f3cee3542c7a4a6" ||
                ItemStore.Read32(data, 0x4f60) == 0xee8a37f0 && random == 0x969a87d5 &&
                items.NextHandle == 0x62c8 && items.Records.Count == 98 &&
                items.LogicalStateSha256() == "382cbd15f2ad460ced3cd75330ee012cb30bdda98a136ef92a27c9a6de70e27f" ||
                ItemStore.Read32(data, 0x4f60) == 0xee8a3dd0 && random == 0xee4aca00 &&
                items.NextHandle == 0x629a && items.Records.Count == 74 &&
                items.LogicalStateSha256() == "c9a3cf0a97f0341b1e334bb6e750a038e848edee667646d388b431b42c192bff" ||
                ItemStore.Read32(data, 0x4f60) == 0xee98d1f2 && random == 0x14af5dad &&
                items.NextHandle == 0x62b8 && items.Records.Count == 89 &&
                items.LogicalStateSha256() == "74c62f1e02ba09caad3fcc14f6d526160417232529a4d1fd305a418b5300a32d" ||
                ItemStore.Read32(data, 0x4f60) == 0xee9c7e3e && random == 0xfa7e5a52 &&
                items.NextHandle == 0x62ba && items.Records.Count == 86 &&
                items.LogicalStateSha256() == "1d60e2cadf7c8d7429200c9698d1240aa1835da39e1e3f7ce50f287d3b72d01a" ||
                ItemStore.Read32(data, 0x4f60) == 0xee80d900 && random == 0x73300b50 &&
                items.NextHandle == 0x62c8 && items.Records.Count == 96 &&
                items.LogicalStateSha256() == "4b3f8fd51414a6865b448b2d5b581d116321b272baa9099d0ccebfcb73a038a0" ||
                ItemStore.Read32(data, 0x4f60) == 0xee94b542 && random == 0x1f810db8 &&
                items.NextHandle == 0x62c6 && items.Records.Count == 94 &&
                items.LogicalStateSha256() == "c290b872d7dd8b4c00a35df90e7a8cb3d076260439edfd3c03d3f0b1c6ff377d")) ||
            level == 7 && !(depth == 10 && data[0x4fce] == 0 ||
                depth == 10 && ItemStore.Read32(data, 0x4f64) == 0xee80d900 &&
                random == 0xdf95d8ca && items.NextHandle == 0x633c && items.Records.Count == 68 &&
                items.LogicalStateSha256() == "6b14f512443578453dff3cfcd5aebf5832e7311f12c8b1b1b559d3df20e95661" ||
                ItemStore.Read32(data, 0x4f64) == 0xee87675e && random == 0xb23c5e5a && items.NextHandle == 0x6336 &&
                items.Records.Count == 65 && items.LogicalStateSha256() == "9f290ec52a3e18b3ed76067eace5291dd017cf409e733e5f1c0cc6533ba1897c") ||
            level == 8 && !(depth == 10 && data[0x4fce] == 0 ||
                depth == 10 && ItemStore.Read32(data, 0x4f68) == 0xee80d900 &&
                random == 0xf94a7b75 && items.NextHandle == 0x63ee && items.Records.Count == 89 &&
                items.LogicalStateSha256() == "f137687648a52b468408ac9963bbe1ded4c488215e175e4f443eb7fe62eb4e13") ||
            level == 9 && !(depth == 11 && data[0x4fce] == 0 ||
                depth == 11 && ItemStore.Read32(data, 0x4f6c) == 0xee80d900 &&
                random == 0xabe5aea7 && items.NextHandle == 0x64a6 && items.Records.Count == 89)
            || level == 10 && depth != 11 ||
            level == 11 && !(depth == 12 && data[0x4fce] == 0 ||
                depth == 12 && ItemStore.Read32(data, 0x4f74) == 0xee87675e &&
                random == 0xae27c5a4 && items.NextHandle == 0x6604 && items.Records.Count == 95 &&
                items.LogicalStateSha256() == "a76fcdb34465e20f7b7603131e9cffc23a836685f408e7c7afa65e0d9cc1ce07") ||
            !(data[0x4fce] == 0 && depth == 12) &&
            level == 12 && !(depth == 12 && ItemStore.Read32(data, 0x4f78) == 0xee87675e &&
                random == 0x5377ddd6 && items.NextHandle == 0x66ee && items.Records.Count == 114 &&
                items.LogicalStateSha256() == "a4f1f1b6301e5fd1e01a6a4491c71b0d328ee5102de4c19bf420cc51ee1f0f19") ||
            !(data[0x4fce] == 0 && depth == 13) &&
            level == 13 && !(depth == 13 && ItemStore.Read32(data, 0x4f7c) == 0xee87675e &&
                random == 0x09de8b23 && items.NextHandle == 0x67a4 && items.Records.Count == 89 &&
                items.LogicalStateSha256() == "0f967aa6f898ee91e1fdc28a24b3b4a899c039f15929e80f4e9b1aa2eb6b167d") ||
            !(data[0x4fce] == 0 && depth == 13) &&
            level == 14 && !(depth == 13 && ItemStore.Read32(data, 0x4f80) == 0xee87675e &&
                random == 0x453bc94e && items.NextHandle == 0x68c2 && items.Records.Count == 136 &&
                items.LogicalStateSha256() == "8eb0bf9a84e56baa54f4628b7367b68a0be115d60449befac1aced954a17ca22") ||
            !(data[0x4fce] == 0 && depth == 14) &&
            level == 15 && !(depth == 14 && ItemStore.Read32(data, 0x4f84) == 0xee87675e &&
                random == 0xe6a9ef0d && items.NextHandle == 0x69ae && items.Records.Count == 119 &&
                items.LogicalStateSha256() == "fc9d25c9068669878d0431a0da8154de5a750f22faf028617c0866076ab6ae93") ||
            !(data[0x4fce] == 0 && depth == 14) &&
            level == 16 && !(depth == 14 && ItemStore.Read32(data, 0x4f88) == 0xee87675e &&
                random == 0x82b51c95 && items.NextHandle == 0x6a5a && items.Records.Count == 84 &&
                items.LogicalStateSha256() == "1968248c03b849df0b2ddee3c0ceda78e56010192b3cc519c34ee102adc169ca") ||
            !(data[0x4fce] == 0 && depth == 15) &&
            level == 17 && !(depth == 15 && ItemStore.Read32(data, 0x4f8c) == 0xee87675e &&
                random == 0x48043914 && items.NextHandle == 0x6b52 && items.Records.Count == 116 &&
                items.LogicalStateSha256() == "f089c831953a7c62ac1dea5a3c15419af3f165a155bae4d9d4666afc6e1d46a0") ||
            !(data[0x4fce] == 0 && depth == 15) &&
            level == 18 && !(depth == 15 && ItemStore.Read32(data, 0x4f90) == 0xee87675e &&
                random == 0x48365ae0 && items.NextHandle == 0x6c46 && items.Records.Count == 123 &&
                items.LogicalStateSha256() == "6448ec1ba5dd002dc2565e9e86bc9eb5752855020f0295cccf421df43739d121") ||
            !(data[0x4fce] == 0 && depth == 16) &&
            level == 19 && !(depth == 16 && ItemStore.Read32(data, 0x4f94) == 0xee87675e &&
                random == 0x20da7f3c && items.NextHandle == 0x6d46 && items.Records.Count == 115 &&
                items.LogicalStateSha256() == "930ecc2340c896cf6b8448fc42f82364cfbd73d11fe64533c55262fb024c631b") ||
            !(data[0x4fce] == 0 && depth == 16) &&
            level == 20 && !(depth == 16 && ItemStore.Read32(data, 0x4f98) == 0xee87675e &&
                random == 0x0a0db901 && items.NextHandle == 0x6e8a && items.Records.Count == 152 &&
                items.LogicalStateSha256() == "6051ba46cce10df2b08140429df9ab0bb8e086b6e6102b21cbdf8813f904c14b")
            )
            throw new NotSupportedException($"C2 additional dungeon traps are unrecovered for level {level}, depth {depth}, seed 0x{ItemStore.Read32(data, 0x4f48 + level * 4):x8}, RNG 0x{random:x8}, next handle 0x{items.NextHandle:x4}, {items.Records.Count} records ({items.LogicalStateSha256()}).");
        if (random != ItemStore.Read32(data, 0x4fca))
            throw new ArgumentException("C2 trap population RNG differs from DS:4fca.", nameof(random));

        RandomStep draw = EpisodeTwoRandomRules.Next(random, depth);
        random = draw.State;
        short attempts = unchecked((short)(draw.Value + ItemStore.Word(data, 0x00a2) * ItemStore.Word(data, 0x4d66)));
        try
        {
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                MapPosition? point = EpisodeTwoDungeonFloorPlacementRules.Find(data, 1, index =>
                {
                    if (!objects.TryGetValue(index, out byte[]? record) || record.Length != 8)
                        throw new InvalidDataException("C2 trap selector references an unrecovered map object.");
                    return new(ItemStore.Word(record, 0), ItemStore.Word(record, 2), record[4], record[5],
                        ItemStore.Word(record, 6));
                }, ref random);
                if (point is null) return;

                ushort kind = EpisodeTwoLevelSelectionRules.Select(0, data.AsSpan(0x0412, 24), depth, ref random);
                if (kind == 11 && ItemStore.Word(data, 0x0096) == 0x1b) kind = 3;
                int cell = 0x0cf2 + (point.Value.X * 64 + point.Value.Y) * 3;
                byte index = data[cell + 2];
                if (index == 0)
                {
                    bool[] occupied = new bool[256];
                    foreach (byte existing in objects.Keys) occupied[existing] = true;
                    index = MapObjectAllocation.FindFreeSlot(occupied);
                    data[cell + 2] = index;
                    if (index == 0) continue;
                    byte[] record = items.AllocateMapObject(out ushort handle);
                    objects.Add(index, record);
                    objectHandles.Add(index, handle);
                    ItemStore.Put(data, 0x4a66 + index * 2, handle);
                }
                if (!objects.TryGetValue(index, out byte[]? mapObject) || mapObject.Length != 8)
                    throw new InvalidDataException("C2 trap allocation returned an unresolved map object.");
                data[cell] = 0x22;
                data[cell + 1] |= 0x11;
                mapObject[4] = (byte)((mapObject[4] & 0x80) | kind);
            }
        }
        finally { ItemStore.Put32(data, 0x4fca, random); }
    }
}
