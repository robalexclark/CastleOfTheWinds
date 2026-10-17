// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:1036; signature and types are provisional.
// Calls: [FUN_1048_0298, FUN_1058_0314, FUN_1058_1178, FUN_10a0_2210, FUN_10a8_2096, USER::INVALIDATERECT]
// Callers: [FUN_1080_070a, FUN_10a8_01e0]

void __cdecl16far FUN_10a8_1036(void)

{
  int iVar1;
  uint uVar2;
  uint uVar3;
  undefined1 *puVar4;
  undefined1 *puVar5;
  uint uVar6;
  undefined2 unaff_CS;
  uint local_8;
  
  FUN_10a8_2096(0x80,((uint)DAT_10f8_4d1c - DAT_10f8_4be8) * 0x20 + 0x10,
                ((uint)DAT_10f8_4d1d - DAT_10f8_3d84) * 0x20 + 0x10);
  local_8 = 0;
  if (DAT_10f8_0480 != 0) {
    puVar4 = (undefined1 *)&DAT_10f8_0ce2;
    do {
      uVar6 = 0;
      puVar5 = puVar4;
      if (DAT_10f8_0482 != 0) {
        do {
          unaff_CS = 0x10a0;
          iVar1 = FUN_10a0_2210(*puVar5);
          if (iVar1 == 0xb) {
            uVar2 = FUN_1058_1178(uVar6,local_8,DAT_10f8_4d1d,DAT_10f8_4d1c);
            if (10 < uVar2) {
              unaff_CS = 0x1058;
              uVar3 = FUN_1058_0314(100);
              if (uVar3 <= (uVar2 - 10) * 2) goto LAB_10a8_10d0;
            }
            unaff_CS = 0x1058;
            puVar5[1] = puVar5[1] | 2;
            puVar5[1] = puVar5[1] & 0xef;
          }
LAB_10a8_10d0:
          uVar6 = uVar6 + 1;
          puVar5 = puVar5 + 3;
        } while (uVar6 < DAT_10f8_0482);
      }
      puVar4 = puVar4 + 0xc0;
      local_8 = local_8 + 1;
    } while (local_8 < DAT_10f8_0480);
  }
  INVALIDATERECT(unaff_CS,0,0,0,DAT_10f8_4eae);
  FUN_1048_0298(0,0x37a);
  return;
}


