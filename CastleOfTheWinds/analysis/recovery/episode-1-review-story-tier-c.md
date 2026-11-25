# Review Story comparison boundary

Scope: original1030:2930,1088:1aee,1088:1c4a and1088:1faa under the declared successful resource/window host, with native GETDC failure taking the original size fallback. This is a callback/presenter comparison, not a whole Windows command proof.

Only DS `4c5c..4c5f` (four bytes, end exclusive4c60) is excluded from the Review differential's raw data equality. Original1088:1c4a stores the old BUTTON WNDPROC from GetWindowLong there at1d21/1d24; it uses it only to restore the button at1d69/1d6d and forward key messages through1088:1faa CallWindowProc. Its numeric far address is a process-local Windows callback identity, not gameplay, an inventory handle or an RNG input. The native test separately asserts the declared host address `00e000f0`; it does not permit arbitrary writes to that range. No gameplay/heap/message/RNG ranges are excluded.

Resource lookup/loading, original text normalization and window callbacks execute in the original binary. Native page15 destruction is compared **through entry to10b0:0000**, before Save As allocates or writes; that boundary is not replaced by successful saving. The HTTP prepared-review test independently encodes a save and resolves the existing shared ending, and the canonical ending/restart gate remains required.

Original USER owner setup, pixel layout, default button procedure internals and relative sibling destruction order remain host limits. Owner-close destroys children without synthesizing Done. WinHelp context10D, failed-resource repaint, post-ending queued-input return and independent whole-window held-out validation remain explicit ledger work. Native repeated page15 destruction tests the winner flag so the ending request is once-only, independent of sibling order.
