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

`1008:35b8` now composes this rule with acknowledgement, the undivided
wrapping wealth snapshot at0834/0836, terminal5/6 cleanup and the actual
29e6/2a74 high-score-window continuation. Public phase4 dispatch and physical
score publication remain unconnected; component proof is not a campaign.

## Owning finalizer and score window

A nonempty4d8e reason permits scoring; nonwinners first emit original1c9.
An empty reason skips acknowledgement and score-file access entirely. Every
case snapshots purse plus bank before inventory destruction, then chooses
phase5/6 from live winner flags. Rejection does not create a score window;
insertion does, including failed write-open. Native29e6 disables frame4cc0
only when CreateWindow succeeds. Its actual parent argument is dungeon4eae;
`scoreWindow.owner` names the frame being disabled, not that parent argument.

Actual2a74 WM_CREATE creates Done/Reset standard buttons (IDs1/2), installs
the304c thunk and writes each returned original button procedure to the SAME
4c5c/4c5e words. The second overwrites the first. The declared positive host
binds distinct nonzero HWNDs and opaque procedure identities; DS remains strict.
Failure of the outer CreateWindow returns normally without disabling the frame.
Standard OS button internals, child/thunk creation failures, focus/layout and
nonclient geometry are not claimed as complete Win3.1 emulation.

Paint executes260c before BeginPaint, including failed BeginPaint. Successful
paint displays at most eight rows and stops at the first empty name. Original
39/db templates show unsigned XP, original difficulty text, reason and stored
clock in days/hours/minutes; stored wealth is not displayed. Text inserted from
a record is not scanned again as formatting syntax. The bitmap/font environment
is declared separately. Successful cached-DC acquisitions/releases keep4140/4142
strict; uninitialized/unavailable DC contexts retain the existing1058:1e92 guard.
No normal03aa actor paint or brush reset is substituted. Original EndPaint uses
main4eae although BeginPaint used the score window; the adapter preserves and
records that mismatch rather than aliasing the windows. The declared host returns
failure for the mismatched pair; native code ignores the result. This is not an
observation of the real Win3.1 EndPaint implementation. The declared host
returns failure for the mismatched pair and native ignores that return; this
is not an observed Win3.1 EndPaint result.

Reset clears all1760 bytes, calls the same26ec writer and invalidates. Done
posts Close and leaves the window open until dispatch. Close enables the frame,
then actual WM_DESTROY restores both button procedures and frees the thunk;
4c5c/4c5e remain unchanged. The software host implements these functional effects
without depending on Win16 procedure identities at runtime.

The parameterized native `terminal-complete` operation executes original35b8,
including actual successful2a74 WM_CREATE. Optional highScoreActions execute
original Paint/Reset/Done/Close callbacks and posted-message dispatch. API calls,
callback entries and original process identities remain available diagnostically.
Comparisons retain complete gameplay DS, heap/cache ownership, messages, RNG,
actual free order, file bytes, live table, row strings and logical window state.
No fixture or new comparison mask was added. The original malformed1759-byte
UI input is retained with its expected empty-row outcome; a separate correctly
sized file exercises displayed rows and failed-write reloads.

The missing public boundary is1000:0d30 phase4/5/6 painting and its host-owned
terminal projection after4dea is freed, plus physical castle1.scr publication.
The current paint guard remains. Prepared ending and historical difficulty0
acceptance do not prove this newly recovered window flow through the browser.
