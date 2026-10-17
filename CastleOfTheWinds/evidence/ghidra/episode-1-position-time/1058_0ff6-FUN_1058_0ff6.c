// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:0ff6; signature and types are provisional.
// Calls: []
// Callers: [FUN_1038_04a4, FUN_1058_0bb0]

undefined2 __cdecl16far FUN_1058_0ff6(void)

{
  int iVar1;
  byte *pbVar2;
  int iVar3;
  int iVar4;
  int iVar5;
  int local_c;
  int local_a;
  
  iVar1 = (uint)DAT_10f8_4d1d - DAT_10f8_4d20;
  if (iVar1 < 0) {
    iVar1 = 0;
  }
  iVar3 = (uint)DAT_10f8_4d1c + DAT_10f8_4d20 + 1;
  if (DAT_10f8_0480 < iVar3) {
    iVar3 = DAT_10f8_0480;
  }
  iVar5 = (uint)DAT_10f8_4d1d + DAT_10f8_4d20 + 1;
  if (DAT_10f8_0482 < iVar5) {
    iVar5 = DAT_10f8_0482;
  }
  local_c = (uint)DAT_10f8_4d1c - DAT_10f8_4d20;
  if (local_c < 0) {
    local_c = 0;
  }
  if (local_c < iVar3) {
    local_a = local_c << 6;
    do {
      if (iVar1 < iVar5) {
        pbVar2 = (byte *)((local_a + iVar1) * 3 + 0xce4);
        iVar4 = iVar1;
        do {
          if ((*pbVar2 != 0) &&
             (*(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[*pbVar2] != 0)) {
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


