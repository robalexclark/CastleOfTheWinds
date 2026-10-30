// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:1036; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, FUN_1088_2290, FUN_1040_1176, FUN_1030_0298, FUN_1040_031a, FUN_1090_2096]
// Callers: [FUN_1090_01e0, FUN_1068_070a]

void __cdecl16far FUN_1090_1036(void)

{
  int iVar1;
  uint uVar2;
  uint uVar3;
  undefined1 *puVar4;
  undefined1 *puVar5;
  uint uVar6;
  undefined2 unaff_CS;
  uint local_8;
  
  FUN_1090_2096(0x80,((uint)DAT_10d8_4e22 - DAT_10d8_4cee) * 0x20 + 0x10,
                ((uint)DAT_10d8_4e23 - DAT_10d8_3d92) * 0x20 + 0x10);
  local_8 = 0;
  if (DAT_10d8_0388 != 0) {
    puVar4 = (undefined1 *)&DAT_10d8_0cf2;
    do {
      uVar6 = 0;
      puVar5 = puVar4;
      if (DAT_10d8_038a != 0) {
        do {
          unaff_CS = 0x1088;
          iVar1 = FUN_1088_2290(*puVar5);
          if (iVar1 == 0xb) {
            uVar2 = FUN_1040_1176(uVar6,local_8,DAT_10d8_4e23,DAT_10d8_4e22);
            if (10 < uVar2) {
              unaff_CS = 0x1040;
              uVar3 = FUN_1040_031a(100);
              if (uVar3 <= (uVar2 - 10) * 2) goto LAB_1090_10d0;
            }
            unaff_CS = 0x1040;
            puVar5[1] = puVar5[1] | 2;
            puVar5[1] = puVar5[1] & 0xef;
          }
LAB_1090_10d0:
          uVar6 = uVar6 + 1;
          puVar5 = puVar5 + 3;
        } while (uVar6 < DAT_10d8_038a);
      }
      puVar4 = puVar4 + 0xc0;
      local_8 = local_8 + 1;
    } while (local_8 < DAT_10d8_0388);
  }
  INVALIDATERECT(unaff_CS,0,0,0,DAT_10d8_4fc6);
  FUN_1030_0298(0,0x37a);
  return;
}


