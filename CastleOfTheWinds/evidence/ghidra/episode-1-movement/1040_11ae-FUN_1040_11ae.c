// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:11ae; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_0780, FUN_1040_0000]

void __stdcall16far FUN_1040_11ae(void)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  undefined2 local_e;
  undefined2 local_a;
  
  iVar1 = (uint)DAT_10f8_4d1d - DAT_10f8_4d20;
  if (iVar1 < 0) {
    iVar1 = 0;
  }
  local_e = (uint)DAT_10f8_4d1c + DAT_10f8_4d20 + 1;
  if (DAT_10f8_0480 < local_e) {
    local_e = DAT_10f8_0480;
  }
  iVar4 = (uint)DAT_10f8_4d1d + DAT_10f8_4d20 + 1;
  if (DAT_10f8_0482 < iVar4) {
    iVar4 = DAT_10f8_0482;
  }
  iVar2 = (uint)DAT_10f8_4d1c - DAT_10f8_4d20;
  if (iVar2 < 0) {
    iVar2 = 0;
  }
  if (iVar2 < local_e) {
    local_a = iVar2 << 6;
    local_e = local_e - iVar2;
    do {
      if (iVar1 < iVar4) {
        iVar2 = (local_a + iVar1) * 3 + 0xce2;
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


