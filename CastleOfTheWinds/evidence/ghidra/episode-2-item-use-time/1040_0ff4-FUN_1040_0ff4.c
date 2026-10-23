// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:0ff4; signature and types are provisional.
// Calls: []
// Callers: [FUN_1020_04a4, FUN_1040_0bb6]

undefined2 __cdecl16far FUN_1040_0ff4(void)

{
  int iVar1;
  byte *pbVar2;
  int iVar3;
  int iVar4;
  int iVar5;
  int local_c;
  int local_a;
  
  iVar1 = (uint)DAT_10d8_4e23 - DAT_10d8_4e26;
  if (iVar1 < 0) {
    iVar1 = 0;
  }
  iVar3 = (uint)DAT_10d8_4e22 + DAT_10d8_4e26 + 1;
  if (DAT_10d8_0388 < iVar3) {
    iVar3 = DAT_10d8_0388;
  }
  iVar5 = (uint)DAT_10d8_4e23 + DAT_10d8_4e26 + 1;
  if (DAT_10d8_038a < iVar5) {
    iVar5 = DAT_10d8_038a;
  }
  local_c = (uint)DAT_10d8_4e22 - DAT_10d8_4e26;
  if (local_c < 0) {
    local_c = 0;
  }
  if (local_c < iVar3) {
    local_a = local_c << 6;
    do {
      if (iVar1 < iVar5) {
        pbVar2 = (byte *)((local_a + iVar1) * 3 + 0xcf4);
        iVar4 = iVar1;
        do {
          if ((*pbVar2 != 0) &&
             (*(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[*pbVar2] != 0)) {
            return 1;
          }
          pbVar2 = pbVar2 + 3;
          iVar4 = iVar4 + 1;
        } while (iVar4 < iVar5);
      }
      local_a = local_a + 0x40;
      local_c = local_c + 1;
    } while (local_c < iVar3);
  }
  return 0;
}


