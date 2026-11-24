namespace CastleOfTheWinds.Game;

public static class PlainItemFactoryRules
{
    // Episode I builders for kinds 6..11, successful logical allocation/reallocation and modes with plain-item bit 1.
    public static byte[] Create(ShopItemRequest request, ReadOnlySpan<byte> definitions, ref uint random)
    {
        if (request.Mode is not (1 or 3 or 65 or 67)) throw new NotSupportedException("Only the recovered plain-equipment factory modes are supported."); // recovery-guard: e1-item-factory-dispatch
        var (count, selection) = request.Kind switch
        {
            6 => (18, 0x1ef),
            7 => (11, 0x29a),
            8 => (14, 0x215),
            9 => (9, 0x20c),
            10 => (3, 0x19a),
            11 => (7, 0x223),
            _ => throw new NotSupportedException("Only equipment kinds 6 through 11 are recovered here.") // recovery-guard: e1-item-factory-dispatch
        };
        if (definitions.Length < 0x258e || request.Subtype >= count) throw new ArgumentException("Invalid item subtype or incomplete original definitions.");
        if (definitions[selection] == 0) throw new ArgumentException("Subtype selection requires the original nonzero fallback entry.", nameof(definitions));
        return request.Kind == 6 ? WeaponFactoryRules.Create(request, definitions, ref random)
            : EffectItemFactoryRules.Create(request, definitions, ref random);
    }
}
