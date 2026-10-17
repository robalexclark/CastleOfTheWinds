// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:175e; signature and types are provisional.
// Calls: [FUN_1068_1ce4]
// Callers: [FUN_1068_1a62, FUN_1080_15a0]

void __cdecl16far FUN_1080_175e(void)

{
  int iVar1;
  uint uVar2;
  int local_8;
  uint local_6;
  
  local_8 = 25000;
  local_6 = 0;
  if (DAT_10f8_4dea != (int *)0x0) {
    uVar2 = (uint)DAT_10f8_4cec;
    if (uVar2 < 0x20) {
      local_8 = (0x20 - uVar2) * -500 + 25000;
      local_6 = -(uint)(25000 < (0x20 - uVar2) * 500);
    }
    else if (0x30 < uVar2) {
      local_8 = uVar2 * 1000 + -23000;
      local_6 = (uint)(0x9e57 < uVar2 * 1000 + 0x4480);
    }
    iVar1 = *DAT_10f8_4dea;
    *(int *)(iVar1 + 0x14) = local_8;
    *(uint *)(iVar1 + 0x16) = local_6;
    FUN_1068_1ce4();
  }
  return;
}


