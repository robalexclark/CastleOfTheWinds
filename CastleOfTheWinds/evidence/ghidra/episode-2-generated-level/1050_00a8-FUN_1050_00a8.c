// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:00a8; signature and types are provisional.
// Calls: [FUN_1040_1f56]
// Callers: [FUN_1038_24ce, FUN_1050_0ab2, FUN_1050_07c0, FUN_10d0_07aa, FUN_1038_2012, FUN_1070_08a6, FUN_1080_1880, FUN_1078_2206, FUN_10b8_0000, FUN_1038_1da4]

int * __cdecl16far FUN_1050_00a8(void)

{
  int iVar1;
  int *piVar2;
  
  piVar2 = (int *)FUN_1040_1f56(0x2d,0x42);
  if (piVar2 != (int *)0x0) {
    iVar1 = *piVar2;
    *(undefined2 *)(iVar1 + 0x26) = 1;
    *(byte *)(iVar1 + 9) = *(byte *)(iVar1 + 9) | 0x80;
    *(undefined2 *)(iVar1 + 0x18) = 0xffff;
    *(undefined2 *)(iVar1 + 0x1a) = 0xffff;
    *(undefined2 *)(iVar1 + 0x14) = 0xffff;
    *(undefined2 *)(iVar1 + 0x16) = 0xffff;
  }
  return piVar2;
}


