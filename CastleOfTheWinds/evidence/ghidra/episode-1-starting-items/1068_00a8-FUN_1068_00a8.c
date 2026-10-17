// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:00a8; signature and types are provisional.
// Calls: [FUN_1058_1f58]
// Callers: [FUN_1088_07ee, FUN_1028_07d0, FUN_10d8_0000, FUN_1050_224c, FUN_1068_07c2, FUN_1050_1b90, FUN_10f0_0000, FUN_1098_0e20, FUN_1090_1140]

int * __cdecl16far FUN_1068_00a8(void)

{
  int iVar1;
  int *piVar2;
  
  piVar2 = (int *)FUN_1058_1f58(0x2d,0x42);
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


