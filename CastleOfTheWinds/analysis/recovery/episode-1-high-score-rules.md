# Episode I score dependency

Source: supplied CASTLE1.EXE SHA-256
`e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0`.
Native routines: `1008:260c` (read), `26ec` (write), `27ba` (rank/insert).
This is a dependency of phase-4 `35b8`, not a complete death/winner flow.

The native file name is resource `027a`, `castle1.scr`, in the executable
folder. The development adapter supplies that file's bytes and declared open
outcomes. It executes the original path construction and CRT calls; it does
not replace the score routines or choose a passing table.

## File and live state

The table is `DS:41e0..48bf`: ten records of `0xb0` bytes. Read mode is `r+b`.
Open failure clears the table. After seeking to the end, `260c:2682` compares
only AX against `0x6e0`, ignoring ftell's high word. Thus a 67,296-byte file
also passes; only its first 1,760 bytes are read. Other low-word lengths clear the table.
Read bytes are XORed with `0x55` into the live table.

Write mode is `w+b`. Successful opening truncates the file, then `26ec:2786`
XORs the live table with `0x55`, writes ten records and closes. It does not
restore decoded DS bytes. Failed write-open leaves the table decoded and
shows the original DS `01a4` error with caption `00b8`; insertion still returns
one. Rejection returns zero, leaves the loaded table decoded, and does not
open for writing. Existing file bytes survive failed opens or rejection.

The adapter models full transfers and open failures. Short reads/writes,
seek/close failures and physical filesystem ownership remain outside this
component's proof; no complete OS/file-error equivalence is claimed.

## Records and ordering

| Offset | Content |
| --- | --- |
| `00` | NUL-terminated name; empty player name copies the native nine-byte fallback |
| `50` | Player XP from `4d06/08` |
| `54` | Wrapping unsigned purse plus bank, divided by 100 |
| `58` | Clock from `3cfa/fc` |
| `5c` | Winner bit 0 and category from `4c60` in bits 1..3; other bits retained |
| `5e` | Original word AND `e000` |
| `60` | NUL-terminated death/winner text |

`27d0..292e` uses separate winner/nonwinner rejection and insertion loops.
Winner clock comparisons are unsigned; nonwinner XP comparisons are signed
32-bit, including their tie behavior. The implementation preserves these
loops, stale record bytes and overlapping shifts rather than sorting by a new
score formula. String scans precede forward copies using the original 16-bit
near-pointer wrapping behavior.

Wealth reuses recovered `1058:16b6/1700` purse denominations and `16e4` bank.
The score stores wealth divided by 100. The later `35b8` snapshot at `0834/36`
uses the undivided wrapping sum and is a separate operation.

## Verification boundary

`score-update` compares original `27ba ->260c/26ec` with `HighScoreRules`,
including full gameplay DS, logical heap/cache ownership, ordered messages,
RNG, return value, live score table and output file bytes. Synthetic inputs
vary category/winner/XP/time/ties, malformed and oversized files, open failures,
coin/bank wrapping, empty names and retained flags. No fixture was generated.

Whole `1000:0d30` phase dispatch, acknowledgement, physical score publication,
score-window callbacks and the public terminal-state projection remain
unrecovered. The composed `1000:1e96` terminal cases5/6/7 now have native phase,
cleanup ownership and outer host-call comparisons; this does not integrate them
with phase4 dispatch or35b8. The paint guard stays in place. Component success does not
prove a completed campaign or a general phase-4 implementation.
