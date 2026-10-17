namespace CastleOfTheWinds.Game;

public readonly record struct InputState(ushort PendingAction, ushort Repeat, ushort FirstRepeat, ushort StairModifier);
public readonly record struct DecodedCommand(ushort Action, InputState State);

public static class InputRules
{
    // Original character decoder: episode I segment 8:0, episode II segment 5:0.
    public static DecodedCommand DecodeCharacter(ushort character, InputState state)
    {
        ushort mode = state.PendingAction;
        if (mode > 0x35) return new(mode, state);
        if (mode != 0)
        {
            if (mode is 0x0b or 0x16 or 0x1a or 0x27 or 0x29 or 0x35)
            {
                ushort direction = character switch
                {
                    'k' => 13, 'u' => 14, 'l' => 15, 'n' => 16,
                    'j' => 17, 'b' => 18, 'h' => 19, 'y' => 20,
                    '.' => 27, _ => 0
                };
                ushort action = character == 13 ? mode : character == 27 ? (ushort)21 :
                    direction == 0 ? (ushort)0 : mode == 0x27 ? (ushort)(direction + (direction == 27 ? 11 : 17)) : direction;
                return new(action, state);
            }
            // Preserve the original low-byte arithmetic for unrecognized pending actions.
            return new(unchecked((byte)(mode - (mode < 0x1a ? 0x16 : 0x29))), state);
        }
        ushort command = character switch
        {
            'k' => 1, 'u' => 2, 'l' => 3, 'n' => 4, 'j' => 5, 'b' => 6, 'h' => 7, 'y' => 8,
            '<' or '(' => 9, '>' or ')' => 10,
            'o' or 'O' => 12, 'c' or 'C' => 23, 'x' or 'X' => 25,
            'g' or 'G' => 28, 'v' or 'V' => 29, ' ' or '.' => 40, 's' or 'S' => 42,
            'K' => 43, 'U' => 44, 'L' => 45, 'N' => 46, 'J' => 47, 'B' => 48, 'H' => 49, 'Y' => 50,
            'i' or 'I' => 51, 'd' or 'D' => 54, 'm' or 'M' or 'z' or 'Z' => 55,
            'f' or 'F' => 58, 'r' => 59, 'R' => 80, _ => 0
        };
        if (command is >= 43 and <= 50) state = state with { Repeat = 1, FirstRepeat = 1 };
        if (character is '(' or ')') state = state with { StairModifier = 1 };
        return new(command, state);
    }

    // GETKEYSTATE(VK_SHIFT) is supplied by the UI as shiftDown; no OS dependency in the game core.
    public static DecodedCommand DecodeNavigationKey(ushort virtualKey, bool shiftDown, InputState state)
    {
        ushort direction = virtualKey switch
        {
            0x26 => 1, 0x21 => 2, 0x27 => 3, 0x22 => 4,
            0x28 => 5, 0x23 => 6, 0x25 => 7, 0x24 => 8, _ => 0
        };
        ushort mode = state.PendingAction;
        if (mode == 0)
        {
            ushort repeat = shiftDown ? (ushort)1 : (ushort)0;
            state = state with { Repeat = repeat, FirstRepeat = repeat };
            return new(virtualKey == 0x0c ? (ushort)40 : direction == 0 ? (ushort)0 :
                (ushort)(direction + (shiftDown ? 42 : 0)), state);
        }
        if (direction == 0 || mode is not (0x0b or 0x16 or 0x1a or 0x27 or 0x29 or 0x35)) return new(0, state);
        return new((ushort)(direction + (mode == 0x27 ? 29 : 12)), state);
    }
}
