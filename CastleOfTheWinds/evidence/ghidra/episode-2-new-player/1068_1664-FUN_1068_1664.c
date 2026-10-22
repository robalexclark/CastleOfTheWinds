// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:1664; signature and types are provisional.
// Calls: [FUN_1050_1cfc]
// Callers: [FUN_1068_14a6, FUN_1050_1a78]

void __cdecl16far FUN_1068_1664(void)

{
  int iVar1;
  uint uVar2;
  int local_8;
  uint local_6;
  
  local_8 = 25000;
  local_6 = 0;
  if (DAT_10d8_4ef0 != (int *)0x0) {
    uVar2 = (uint)DAT_10d8_4df2;
    if (uVar2 < 0x20) {
      local_8 = (0x20 - uVar2) * -500 + 25000;
      local_6 = -(uint)(25000 < (0x20 - uVar2) * 500);
    }
    else if (0x30 < uVar2) {
      local_8 = uVar2 * 1000 + -23000;
      local_6 = (uint)(0x9e57 < uVar2 * 1000 + 0x4480);
    }
    iVar1 = *DAT_10d8_4ef0;
    *(int *)(iVar1 + 0x14) = local_8;
    *(uint *)(iVar1 + 0x16) = local_6;
    FUN_1050_1cfc();
  }
  return;
}


