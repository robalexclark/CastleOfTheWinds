// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1048:00ca; signature and types are provisional.
// Calls: [USER::MESSAGEBOX, USER::UPDATEWINDOW, USER::SETSCROLLPOS, FUN_1060_523a, USER::SCROLLWINDOW, FUN_1058_1fac, USER::GETDC, USER::GETCLIENTRECT, USER::RELEASEDC, USER::DRAWTEXT]
// Callers: [FUN_1090_0874, FUN_1090_1140, FUN_1080_070a, FUN_10a8_2e56, FUN_1090_0f48, FUN_1058_1398, FUN_1048_1120, FUN_10a8_33d2, FUN_1090_340a, FUN_10a8_0808, FUN_1040_149e, FUN_1088_0b70, FUN_1090_1e62, FUN_1090_0d76, FUN_10a8_2ffe, FUN_1048_0f08, FUN_10a8_0000, FUN_1038_0e2e, FUN_10a8_368c, FUN_1048_0674, FUN_1058_155c, FUN_1068_0326, FUN_10a8_359c, FUN_1048_0948, FUN_1080_118e, FUN_1090_3148, FUN_1080_146c, FUN_10a8_313e, FUN_10a8_1308, FUN_1048_0298, FUN_1038_0af6, FUN_10a8_3266, FUN_1090_0cd6]

void __stdcall16far FUN_1048_00ca(int param_1,char *param_2)

{
  undefined2 *puVar1;
  char *pcVar2;
  undefined2 *puVar3;
  int iVar4;
  uint uVar5;
  int unaff_BP;
  undefined2 *puVar6;
  undefined2 *puVar7;
  char *pcVar8;
  undefined2 unaff_CS;
  undefined2 uVar9;
  undefined2 unaff_SS;
  undefined2 uVar10;
  undefined1 local_10 [6];
  uint local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if ((DAT_10f8_4eb6 == '\x02') && (param_1 != 0)) {
    MESSAGEBOX(unaff_CS,0,0xb8,0x10f8,param_2,0x10f8);
  }
  uVar9 = 0x1060;
  local_8 = FUN_1060_523a(param_2);
  if (local_8 != 0) {
    if (DAT_10f8_3d2a != 0) {
      uVar9 = 0x1058;
      FUN_1058_1fac(DAT_10f8_3d2a);
    }
    puVar7 = (undefined2 *)&DAT_10f8_3d2a;
    puVar6 = (undefined2 *)&DAT_10f8_3d2c;
    for (iVar4 = 0x1d; iVar4 != 0; iVar4 = iVar4 + -1) {
      puVar3 = puVar7;
      puVar7 = puVar7 + 1;
      puVar1 = puVar6;
      puVar6 = puVar6 + 1;
      *puVar3 = *puVar1;
    }
    DAT_10f8_3d64 = local_8;
    local_6 = GETDC(uVar9,DAT_10f8_4958);
    if (local_6 == 0) {
      puVar7 = (undefined2 *)&DAT_10f8_4bec;
      puVar6 = (undefined2 *)&DAT_10f8_4bee;
      for (iVar4 = 0x1d; iVar4 != 0; iVar4 = iVar4 + -1) {
        puVar3 = puVar7;
        puVar7 = puVar7 + 1;
        puVar1 = puVar6;
        puVar6 = puVar6 + 1;
        *puVar3 = *puVar1;
      }
    }
    else {
      GETCLIENTRECT(0x2cf0,local_10,unaff_SS);
      local_a = 0;
      uVar5 = 0xffff;
      pcVar8 = param_2;
      do {
        if (uVar5 == 0) break;
        uVar5 = uVar5 - 1;
        pcVar2 = pcVar8;
        pcVar8 = pcVar8 + 1;
      } while (*pcVar2 != '\0');
      DRAWTEXT(0x2cf0,0x450,local_10,unaff_SS,~uVar5 - 1,param_2,0x10f8);
      puVar7 = (undefined2 *)&DAT_10f8_4bec;
      puVar6 = (undefined2 *)&DAT_10f8_4bee;
      for (iVar4 = 0x1d; iVar4 != 0; iVar4 = iVar4 + -1) {
        puVar3 = puVar7;
        puVar7 = puVar7 + 1;
        puVar1 = puVar6;
        puVar6 = puVar6 + 1;
        *puVar3 = *puVar1;
      }
      DAT_10f8_4c26 = local_a;
      RELEASEDC(0x2cf0,local_6);
    }
    uVar10 = DAT_10f8_4958;
    SCROLLWINDOW(0x2cf0,0,0,0,0,
                 ((DAT_10f8_4cba - (local_a / DAT_10f8_4134 - DAT_10f8_48c0)) + -0x1e) *
                 DAT_10f8_4134,0);
    DAT_10f8_4cba = 0x1e - DAT_10f8_48c0;
    uVar9 = DAT_10f8_4958;
    SETSCROLLPOS(0x2cf0,1,DAT_10f8_4cba,1);
    UPDATEWINDOW(0x2cf0,DAT_10f8_4958,uVar9,uVar10);
  }
  return;
}


