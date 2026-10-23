// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:0f68; signature and types are provisional.
// Calls: [FUN_1090_2096, KERNEL::LOCALUNLOCK, FUN_1030_0298, KERNEL::LOCALLOCK, USER::INVALIDATERECT]
// Callers: [FUN_1068_070a, FUN_1090_01e0]

void __cdecl16far FUN_1090_0f68(void)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  undefined2 unaff_CS;
  uint local_8;
  uint local_6;
  
  FUN_1090_2096(0x80,((uint)DAT_10d8_4e22 - DAT_10d8_4cee) * 0x20 + 0x10,
                ((uint)DAT_10d8_4e23 - DAT_10d8_3d92) * 0x20 + 0x10);
  local_8 = 0;
  if (DAT_10d8_0388 != 0) {
    iVar3 = 0xcf2;
    do {
      local_6 = 0;
      iVar4 = iVar3;
      if (DAT_10d8_038a != 0) {
        do {
          bVar1 = *(byte *)(iVar4 + 2);
          if (bVar1 != 0) {
            iVar2 = LOCALLOCK(unaff_CS,((undefined2 *)&DAT_10d8_4a66)[bVar1]);
            if (*(int *)(iVar2 + 2) != 0) {
              *(byte *)(iVar4 + 1) = *(byte *)(iVar4 + 1) | 2;
            }
            unaff_CS = 0x32f0;
            LOCALUNLOCK(0x32f0,((undefined2 *)&DAT_10d8_4a66)[bVar1]);
          }
          local_6 = local_6 + 1;
          iVar4 = iVar4 + 3;
        } while (local_6 < DAT_10d8_038a);
      }
      iVar3 = iVar3 + 0xc0;
      local_8 = local_8 + 1;
    } while (local_8 < DAT_10d8_0388);
  }
  INVALIDATERECT(unaff_CS,0,0,0,DAT_10d8_4fc6);
  FUN_1030_0298(0,0x379);
  return;
}


