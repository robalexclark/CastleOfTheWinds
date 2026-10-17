// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:1590; signature and types are provisional.
// Calls: [FUN_1090_15d4]
// Callers: [FUN_1090_0874]

void __stdcall16far FUN_1090_1590(int param_1)

{
  FUN_1090_15d4(1,*(undefined1 *)(param_1 + 0x19),*(undefined1 *)(param_1 + 0x18),param_1);
  if ((*(char *)(param_1 + 0x16) == *(char *)(param_1 + 0x18)) &&
     (*(char *)(param_1 + 0x17) == *(char *)(param_1 + 0x19))) {
    *(undefined1 *)(param_1 + 0x18) = 0xff;
  }
  return;
}


