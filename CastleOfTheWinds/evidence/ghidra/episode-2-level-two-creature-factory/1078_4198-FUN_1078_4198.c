// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:4198; signature and types are provisional.
// Calls: [FUN_1078_4204, FUN_1020_0ad6]
// Callers: [FUN_1078_1142]

void __stdcall16far FUN_1078_4198(int param_1)

{
  byte bVar1;
  uint uVar2;
  
  bVar1 = *(byte *)(param_1 + 0x14);
  DAT_10d8_023e = 0;
  uVar2 = (uint)bVar1;
  if (DAT_10d8_0098 == 1) {
    FUN_1020_0ad6();
  }
  while (uVar2 != 0) {
    *(char *)(param_1 + 0x13) = *(char *)(param_1 + 0x13) + '\x01';
    if (*(char *)(param_1 + 0x13) == *(char *)(param_1 + 0x12)) {
      *(undefined1 *)(param_1 + 0x13) = 0;
    }
    FUN_1078_4204(uVar2 - 1 == 0,(uint)*(byte *)(param_1 + 0x13) * 4 + param_1 + 0x22,param_1);
    uVar2 = uVar2 - 1;
  }
  return;
}


