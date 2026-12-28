using Godot;
using CastleOfTheWinds.Runtime;
using CastleOfTheWinds.Recovery;
using System;
using System.Collections.Generic;

public partial class Main
{
    readonly Dictionary<(string, string), Texture2D> icons = new();

    readonly Dictionary<(bool, byte), Texture2D> trapIcons = new();

    Texture2D TrapIcon(TrapView trap, bool? actTwo = null)
    {
        if (trap.Icon == 0) return Glyph(Flame, Spark);
        var key = (actTwo ?? (second != null), trap.Icon);
        if (trapIcons.TryGetValue(key, out var texture)) return texture;
        var source = ImageFor(key.Item1 ? 2 : 1);
        var dib = source.Data(source.Resources[Images.GroupIconIndex(source, trap.Icon)]);
        // Original 32x32, 4-bit Windows icon: 16 BGR palette entries, bottom-up pixels, then the AND mask.
        if (dib.Length < 744 || BitConverter.ToInt32(dib, 0) != 40 || BitConverter.ToInt32(dib, 4) != 32 ||
            BitConverter.ToInt32(dib, 8) != 64 || BitConverter.ToUInt16(dib, 14) != 4 || BitConverter.ToInt32(dib, 16) != 0)
            throw new System.IO.InvalidDataException("Unsupported trap icon format.");
        using var pixels = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
        {
            if ((dib[616 + y * 4 + x / 8] & (128 >> (x % 8))) != 0) continue;
            int pair = dib[104 + y * 16 + x / 2];
            int color = 40 + 4 * (x % 2 == 0 ? pair >> 4 : pair & 15);
            pixels.SetPixel(x, 31 - y, Color.Color8(dib[color + 2], dib[color + 1], dib[color]));
        }
        return trapIcons[key] = ImageTexture.CreateFromImage(pixels);
    }

    Texture2D Glyph(string color, string path)
    {
        if (icons.TryGetValue((color, path), out var texture)) return texture;
        // A single small vector palette keeps the book, quick slots and pack consistent.
        var svg = $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="32" height="32" viewBox="0 0 32 32">
              <defs><linearGradient id="metal" x1="0" y1="0" x2="0.45" y2="1">
                <stop stop-color="#fff8d9"/><stop offset=".44" stop-color="#{color}"/><stop offset="1" stop-color="#{color}" stop-opacity=".32"/>
              </linearGradient></defs>
              <path d="{path}" fill="url(#metal)" fill-rule="evenodd" stroke="#{color}" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round"/>
            </svg>
            """;
        using var image = new Image();
        if (image.LoadSvgFromString(svg, 2) != Error.Ok) throw new InvalidOperationException("Cannot render inventory icon.");
        image.Resize(32, 32, Image.Interpolation.Lanczos);
        return icons[(color, path)] = ImageTexture.CreateFromImage(image);
    }

    const string Gold = "edba65", Ice = "77dcff", Violet = "c7a1ff", Jade = "6de4b3", Flame = "ff8654";
    const string Shield = "M16 3L27 7Q28 21 16 29Q4 21 5 7Z M16 7V24Q23 18 23 10Z";
    const string Blade = "M5 27L12 19M6 15L17 26M10 17L24 3L29 3L28 9L15 22Z M14 18L25 7 M3 26L6 29";
    const string Eye = "M2 16Q16 -2 30 16Q16 34 2 16Z M11 16a5 5 0 1 0 10 0a5 5 0 1 0 -10 0 M15 16h2";
    const string Spark = "M16 2L19 12L29 16L19 20L16 30L13 20L3 16L13 12Z M5 5L8 8M24 24L27 27M5 27L8 24M24 8L27 5";
    Texture2D BookIcon() => Glyph(Gold, "M16 9Q9 4 3 6V25Q10 23 16 28Q22 23 29 25V6Q23 4 16 9V28 M6 11L12 13M6 15L12 17M20 13L26 11M20 17L26 15");
    Texture2D SpellIcon(int id) => id switch
    {
        0 or 14 or 27 or 30 => Glyph(Jade, "M12 4H20V12H28V20H20V28H12V20H4V12H12Z M4 5L7 8M24 25L27 28"),
        1 or 6 or 8 or 9 => Glyph(id switch { 1 => Gold, 6 => Violet, 8 => Flame, _ => Ice }, Eye),
        2 => Glyph("ffe083", Spark),
        3 => Glyph("60e4ff", "M4 28L21 11M12 8L29 3L24 20L20 12Z M3 20L12 11M12 29L21 20M5 5V11M2 8H8"),
        4 or 25 or 26 or 34 => Glyph(id == 26 ? Gold : Violet, "M6 28V14C6 0 26 0 26 14V28H21V14C21 6 11 6 11 14V28Z M12 20H29M24 15L29 20L24 25"),
        5 or 18 or 19 or 20 or 21 or 22 => Glyph(id switch { 18 => Flame, 19 => Ice, 20 => Gold, 21 => Jade, _ => Violet }, Shield),
        7 or 13 => Glyph(Ice, "M16 2V30M4 9L28 23M4 23L28 9M11 5L16 10L21 5M11 27L16 22L21 27M4 15L9 12L9 6M23 26V20L28 17M4 17L9 20V26M23 6V12L28 15"),
        10 => Glyph(Gold, "M20 20L29 29M4 14a10 10 0 1 0 20 0a10 10 0 1 0 -20 0M8 14a6 6 0 1 0 12 0a6 6 0 1 0 -12 0"),
        11 => Glyph(Jade, "M5 29L22 9M9 23Q3 6 29 3L24 14L18 16L22 17Q17 24 9 23Z"),
        12 => Glyph(Jade, "M12 4H20V12L28 24Q30 28 25 28H7Q2 28 4 24L12 12ZM10 4H22M9 19H23"),
        15 or 28 => Glyph(Flame, "M15 29C3 27 3 17 8 10Q9 16 13 16Q18 9 15 2Q24 6 22 15L26 10Q32 26 15 29ZM16 28Q9 24 17 16Q24 25 16 28Z"),
        16 or 29 => Glyph(Gold, "M16 3H26L18 13H26L7 30L13 18H6Z"),
        17 => Glyph(Violet, "M13 21L8 26Q3 30 2 24L3 21L10 14M19 11L24 6Q29 2 30 8L29 11L22 18M11 4L14 10M18 22L21 28M8 9L4 8M24 23L28 24M10 22L22 10"),
        23 => Glyph(Violet, "M17 3C0 3 0 29 17 29Q26 29 29 20C16 25 8 11 17 3Z M24 5V13M20 9H28"),
        24 => Glyph(Violet, "M7 4H25Q25 12 17 16Q25 20 25 28H7Q7 20 15 16Q7 12 7 4ZM6 4H26M6 28H26"),
        31 => Glyph(Violet, "M4 13Q7 3 20 6V2L28 10L18 13L20 9Q10 6 4 13ZM28 19Q25 29 12 26V30L4 22L14 19L12 23Q22 26 28 19Z"),
        32 => Glyph(Flame, "M3 26L6 9L12 22L16 3L20 22L26 9L29 26Z"),
        33 => Glyph(Jade, "M3 6L15 16L3 26L8 16ZM15 6L29 16L15 26L21 16Z"),
        35 => Glyph(Violet, "M3 9L10 5L17 9L10 14ZM3 12L9 17V27L3 22ZM12 17L18 12V22L12 27ZM16 5L22 3L29 7L23 12ZM22 15L29 10V20L22 25Z"),
        _ => Glyph(Violet, Spark)
    };

    ItemKind Kind(ushort handle) => game?.GetItemKind(handle) ?? second.GetItemKind(handle);
    Texture2D GearIcon(ushort handle) => GearIcon(Kind(handle));
    Texture2D GearIcon(ItemKind item)
    {
        var (kind, variant) = item;
        return kind switch
        {
            1 => Glyph(Jade, "M12 3H20V7H18V12C30 16 27 29 16 29S2 16 14 12V7H12Z M8 19Q12 17 16 19T24 19M12 7H20"),
            2 when variant == 1 => BookIcon(),
            2 => Glyph("ffe3ab", "M7 4H26Q31 4 29 11H24V24Q24 28 20 28H4Q1 27 3 21H7Z M7 4Q11 4 10 10H24M3 21H19Q17 27 21 28M12 14H20M11 17H17"),
            3 => Glyph(Violet, "M3 27L19 11L21 13L5 29Z M20 3L24 7L30 7L26 11L26 17L22 13L16 13L20 9Z M10 4V10M7 7H13"),
            4 => Glyph(Ice, "M7 29L16 12Q10 4 22 2L28 7L24 15L19 14L10 30Z M19 7L23 6L24 10L20 11Z"),
            5 => Glyph(Gold, "M4 3L16 15L28 3M16 12L23 20L16 29L9 20Z M16 17L19 20L16 24L13 20Z"),
            6 when variant is 4 or 10 or 13 => Glyph("b6d4ed", "M5 29L23 5M14 5Q23 11 26 18L30 9L20 3ZM3 27L7 30"),
            6 when variant is 1 or 3 or 8 or 9 or 11 or 15 => Glyph("c9d8e5", "M6 27L21 10M4 26L7 29M12 8L18 2L30 14L24 20Z"),
            6 when variant is 5 or 6 => Glyph(Gold, "M4 29L23 10M18 10L29 2L23 15Z"),
            6 when variant == 2 => Glyph("e4cf99", "M5 26L14 17M9 13L19 23M12 16L27 5L17 21Z M4 24L8 28L5 30L2 27Z"),
            6 => Glyph("b7ddf9", Blade),
            7 => Glyph("e4a269", "M9 4L13 7H19L23 4L29 9L26 15L23 13L24 28H8L9 13L6 15L3 9Z M10 9L16 15L22 9M9 21H23M13 25H19"),
            8 => Glyph(Gold, Shield),
            9 => Glyph("b5cee7", "M4 25V14Q4 5 16 3Q28 5 28 14V25L21 29V19L25 15H18L16 24L14 15H7L11 19V29Z M16 4V11"),
            10 => Glyph("ecb978", "M6 9L19 3L27 23L14 29Z M8 13L21 7M12 24L25 18M14 15L19 13L20 17L15 19Z"),
            11 => Glyph("e7ac75", "M10 27V23L4 15Q2 11 6 11L10 15V6Q10 2 14 5V13V4Q16 1 18 4V13V6Q20 3 22 6V14V9Q26 6 26 10V18L23 23V28Z M11 22H23"),
            12 => Glyph(Violet, "M10 7Q16 0 22 7L29 28L16 25L3 28Z M10 7L16 12L22 7M16 12L12 24"),
            13 => Glyph(Gold, "M6 19a10 10 0 1 0 20 0a10 10 0 1 0 -20 0M9 19a7 7 0 1 0 14 0a7 7 0 1 0 -14 0M10 6L13 3H19L22 6L16 12Z"),
            14 => Glyph("d49467", "M7 4H21L19 17L28 23V28H6L8 17Z M8 10H20M7 24H28"),
            15 => Glyph(Gold, "M3 10H29V22H3Z M11 12H21V20H11Z M15 16H20"),
            16 when variant is 5 or 8 or 9 => Glyph(Gold, "M3 25V12Q3 6 9 6H23Q29 6 29 12V25Z M3 15H29M13 13H19V19H13Z M8 6V25M24 6V25"),
            16 => Glyph("dba268", "M6 27V13Q6 6 12 6H20Q26 6 26 13V27Z M12 6V3H20V6M6 13L16 17L26 13M11 20H21V24H11Z"),
            17 => Glyph("e99458", "M3 19Q3 7 16 7T29 19Q29 25 23 25H9Q3 25 3 19Z M9 10L12 17M15 8L18 15M21 9L24 16"),
            18 => Glyph(Gold, "M3 11a9 5 0 1 0 18 0a9 5 0 1 0 -18 0M3 11V20Q3 24 11 24M3 16Q4 19 11 19M13 21a8 8 0 1 0 16 0a8 8 0 1 0 -16 0M21 16V26"),
            19 => SpellIcon(4),
            20 => Glyph("f5d597", "M6 3L15 5L26 3L25 16L28 29L16 27L5 29L7 18Z M11 11H21M11 15H19M10 19H21M11 23H16"),
            _ => Glyph(Gold, "M3 10L16 4L29 10V23L16 29L3 23ZM3 10L16 16L29 10M16 16V29")
        };
    }
}
