// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:3108; signature and types are provisional.
// Calls: []
// Callers: [FUN_10a8_33d2, FUN_10a8_34fa, FUN_10a8_313e, FUN_10a8_3266, FUN_10a8_359c, FUN_10a8_0808]

void __stdcall16far FUN_1090_3108(int param_1)

{
  *(byte *)(param_1 + 10) = *(byte *)(param_1 + 10) | 0x85;
  *(byte *)(param_1 + 10) = *(byte *)(param_1 + 10) & 0xf7;
  *(undefined2 *)(param_1 + 0x1a) =
       CONCAT11((char)((uint)*(undefined2 *)(param_1 + 0x1a) >> 8),
                (char)*(undefined2 *)(param_1 + 0x1a) + -10);
  *(undefined1 *)(param_1 + 0x18) = DAT_10f8_4d1c;
  *(undefined1 *)(param_1 + 0x19) = DAT_10f8_4d1d;
  return;
}


