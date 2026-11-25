# Character Details default icon identity

Scope: `character-details-command`, original menu BC →1030:1b90/1be6.
The sole data exception is DS `[4d24,4d26)`, the process-local HICON written
when OK selects the default avatar. This occurs with the custom flag off, or
with an enabled custom flag whose existing filename is empty. Cancel and an
unchanged nonempty custom-icon path retain strict comparison of this word.

Original 1030:2126..2147 selects group323/324 from the appearance byte, calls
USER.LoadIcon, and stores its returned handle at4d24. The native host declares
that identity independently as `0x4000 + resource`; tests assert its exact value
and every requested icon group, including INIT preview and difficulty253..256.
The managed view selects those original groups through Images.GroupIconIndex.
Its resolved resource names are checked against the shipped NE group directory,
and HTTP checks fetch the selected original ICO resources. No fake native HICON
is installed in production. Existing custom-icon handles remain untouched.

Appearance4d22, custom mode4d23, the full80-byte name and filename buffers,
attributes, inventory/heap, messages, clock and ordered RNG stay strict. The
whole queued-command tail is compared. No other pointer, window range or
serialized gameplay field is normalized. Native raw saves can contain the
process-local HICON; C# own-save round trips preserve their stored value while
rendering the default avatar from its original logical resource. Original-EXE
loading of C# saves remains the separate stretch target.

Changed custom-icon file loading at1030:0e16 and arbitrary USER activation/lifetime
remain unrecovered. This exception does not establish their equivalence or
justify ignoring any later gameplay dependency on unrepresented storage.
