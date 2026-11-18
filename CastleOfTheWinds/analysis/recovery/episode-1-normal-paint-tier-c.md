# Episode I normal-paint brush latch: bounded Tier C justification

This is a static source/instruction review, not a captured state, runtime fixture,
new admission, or claim that the full painter is recovered.

## Exact proposed comparison exception

Exclude only DS bytes `[0x05b4, 0x05b6)` when comparing the original and managed
normal-paint operation. The word records cached GDI brush-origin validity.
It does not control gameplay painting writes. Do not apply this exclusion to
unrelated operations or expand it to nearby words.

Keep DS `0x05b2` (map display option), `0x4104..0x4123` (building flags), actor
record seen bits, every other gameplay/structural DS byte, records, clock,
queues, messages and RNG sequence strict. The managed normal-paint entry still
sets this latch to zero as native `10a0:137e` does. This exception acknowledges
that the managed semantic painter does not model later GDI brush adjustments.

## Shipped source identity and bounded exhaustive direct-reference check

Input: `castwind/castle1/CASTLE1.EXE`.
SHA-256: `e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`.

Read the MZ `e_lfanew` pointer at file offset `0x3c`, assert the NE signature,
read the NE segment count at `NE+0x1c`, segment table offset at `NE+0x22`, and
alignment shift at `NE+0x32`. For every allocated segment whose segment flags
do not have bit 0 set (code), scan its complete file bytes for little-endian
`b4 05`. The shipped file has 32 segments and alignment shift 4. There are
exactly three matches in code, all in segment index 21 (logical `10a0`):

| Operand byte offset | Decoded instruction | Role |
| --- | --- | --- |
| `10a0:0a84` | `10a0:0a82 CMP word ptr [0x05b4],0` | Sole direct read |
| `10a0:13cf` | `10a0:13cd MOV word ptr [0x05b4],0` | Brush-origin reset |
| `10a0:2a1d` | `10a0:2a1b MOV word ptr [0x05b4],1` | Special terrain drawing invalidates cached origin |

This check finds direct address/immediate references, not arbitrary computed
aliasing. The existing complete recovered routines containing the matches and
their relevant callees supply the semantic proof below; no additional direct
reference was found in another shipped code segment.

## Instruction and call-path proof

Paths below are relative to `CastleOfTheWinds/evidence/ghidra/`.

* `episode-1-objects/10a0_08c4-FUN_10a0_08c4.c`, brush block around lines
  90–100: the sole read occurs only after resolving a nonzero terrain brush.
  A nonzero latch calls `10a0:13de`, then execution rejoins `SETRECT/FILLRECT`.
  It does not condition the later actor visibility/seen-bit path or building
  flags. Both branch outcomes continue to the same remaining tile painter.
* `episode-1-drawing/10a0_13de-FUN_10a0_13de.c`: selected brush classes call
  `10a0:137e`; no gameplay mutation or gameplay-dependent return is produced.
* `episode-1-rendering/10a0_137e-FUN_10a0_137e.c`: loops over brush handles
  with `UNREALIZEOBJECT`, calls `CLIENTTOSCREEN` and `SETBRUSHORG`, then clears
  the latch at `10a0:13cd`. Only GDI setup, stack-local coordinates and this
  latch are written by the routine.
* `episode-1-drawing/10a0_23a6-FUN_10a0_23a6.asm`, `10a0:2a1b`: special
  terrain drawing sets the latch after its GDI operations.
* `episode-1-rendering/10a0_03aa-FUN_10a0_03aa.c`: normal paint resets brush
  origins before its tile pass. Actor-registry processing is a separate later
  call to `10a0:1106`; the latch is not an input to actor visibility or seen
  state.

The relevant special terrain categories are hexadecimal `0x21,0x23,0x25,
0x27,0x30,0x32,0x34,0x36` (ASCII `! # % ' 0 2 4 6`), not decimal 21 etc.
They are selected from `CS10a0:[0x10f + terrain*4]`. Examples from the shipped
table, with terrain IDs written in decimal: `132→0x30`, `134→0x32`,
`136→0x34`, `138→0x36`, `144→0x21`, `146→0x23`, `148→0x25`, `150→0x27`,
`182→0x36`.

## Scope conclusion

Native and managed normal painting can legitimately leave different values
in this word while preserving all gameplay and structural behavior. Recording
that single word as incidental avoids recovering pixel/GDI brush details that
are outside the port's agreed fidelity boundary. It does not permit skipping
the painter's real building-flag, actor-seen, or dirty-region side effects.
