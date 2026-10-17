// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:0f68; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1048_0298, KERNEL::LOCALLOCK, USER::INVALIDATERECT, FUN_10a8_2096]
// Callers: [FUN_10a8_01e0, FUN_1080_070a]

void __cdecl16far FUN_10a8_0f68(void)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  undefined2 unaff_CS;
  uint local_8;
  uint local_6;
  
  FUN_10a8_2096(0x80,((uint)DAT_10f8_4d1c - DAT_10f8_4be8) * 0x20 + 0x10,
                ((uint)DAT_10f8_4d1d - DAT_10f8_3d84) * 0x20 + 0x10);
  local_8 = 0;
  if (DAT_10f8_0480 != 0) {
    iVar3 = 0xce2;
    do {
      local_6 = 0;
      iVar4 = iVar3;
      if (DAT_10f8_0482 != 0) {
        do {
          bVar1 = *(byte *)(iVar4 + 2);
          if (bVar1 != 0) {
            iVar2 = LOCALLOCK(unaff_CS,((undefined2 *)&DAT_10f8_4960)[bVar1]);
            if (*(int *)(iVar2 + 2) != 0) {
              *(byte *)(iVar4 + 1) = *(byte *)(iVar4 + 1) | 2;
            }
            unaff_CS = 0x2cf0;
            LOCALUNLOCK(0x2cf0,((undefined2 *)&DAT_10f8_4960)[bVar1]);
          }
          local_6 = local_6 + 1;
          iVar4 = iVar4 + 3;
        } while (local_6 < DAT_10f8_0482);
      }
      iVar3 = iVar3 + 0xc0;
      local_8 = local_8 + 1;
    } while (local_8 < DAT_10f8_0480);
  }
  INVALIDATERECT(unaff_CS,0,0,0,DAT_10f8_4eae);
  FUN_1048_0298(0,0x379);
  return;
}


