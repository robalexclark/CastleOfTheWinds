// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:1fd8; signature and types are provisional.
// Calls: [FUN_1090_2044, FUN_1038_0ad6]
// Callers: [FUN_1090_0874]

void __stdcall16far FUN_1090_1fd8(int param_1)

{
  byte bVar1;
  uint uVar2;
  
  bVar1 = *(byte *)(param_1 + 0x14);
  DAT_10f8_0330 = 0;
  uVar2 = (uint)bVar1;
  if (DAT_10f8_0098 == 1) {
    FUN_1038_0ad6();
  }
  while (uVar2 != 0) {
    *(char *)(param_1 + 0x13) = *(char *)(param_1 + 0x13) + '\x01';
    if (*(char *)(param_1 + 0x13) == *(char *)(param_1 + 0x12)) {
      *(undefined1 *)(param_1 + 0x13) = 0;
    }
    FUN_1090_2044(uVar2 - 1 == 0,(uint)*(byte *)(param_1 + 0x13) * 4 + param_1 + 0x22,param_1);
    uVar2 = uVar2 - 1;
  }
  return;
}


