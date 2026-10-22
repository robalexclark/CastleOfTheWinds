// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:11d2; signature and types are provisional.
// Calls: []
// Callers: [FUN_1028_0000, FUN_1028_07a4]

void __stdcall16far FUN_1028_11d2(void)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  undefined2 local_e;
  undefined2 local_a;
  
  iVar1 = (uint)DAT_10d8_4e23 - DAT_10d8_4e26;
  if (iVar1 < 0) {
    iVar1 = 0;
  }
  local_e = (uint)DAT_10d8_4e22 + DAT_10d8_4e26 + 1;
  if (DAT_10d8_0388 < local_e) {
    local_e = DAT_10d8_0388;
  }
  iVar4 = (uint)DAT_10d8_4e23 + DAT_10d8_4e26 + 1;
  if (DAT_10d8_038a < iVar4) {
    iVar4 = DAT_10d8_038a;
  }
  iVar2 = (uint)DAT_10d8_4e22 - DAT_10d8_4e26;
  if (iVar2 < 0) {
    iVar2 = 0;
  }
  if (iVar2 < local_e) {
    local_a = iVar2 << 6;
    local_e = local_e - iVar2;
    do {
      if (iVar1 < iVar4) {
        iVar2 = (local_a + iVar1) * 3 + 0xcf2;
        iVar3 = iVar4 - iVar1;
        do {
          *(byte *)(iVar2 + 1) = *(byte *)(iVar2 + 1) | 2;
          iVar2 = iVar2 + 3;
          iVar3 = iVar3 + -1;
        } while (iVar3 != 0);
      }
      local_a = local_a + 0x40;
      local_e = local_e + -1;
    } while (local_e != 0);
  }
  return;
}


