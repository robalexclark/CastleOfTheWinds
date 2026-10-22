// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1030:00ca; signature and types are provisional.
// Calls: [USER::GETDC, USER::GETCLIENTRECT, USER::UPDATEWINDOW, USER::SCROLLWINDOW, FUN_1040_1faa, USER::DRAWTEXT, USER::RELEASEDC, USER::SETSCROLLPOS, USER::MESSAGEBOX, FUN_1048_54a8]
// Callers: [FUN_1068_1094, FUN_1090_311a, FUN_1078_3074, FUN_1020_0e2e, FUN_1030_0e48, FUN_1090_0808, FUN_1078_4022, FUN_1090_3390, FUN_1078_561c, FUN_1078_1aa0, FUN_1090_0000, FUN_1030_063c, FUN_1090_3242, FUN_1030_1060, FUN_1078_58de, FUN_1078_1b8e, FUN_1090_364a, FUN_1068_070a, FUN_1078_2518, FUN_1030_0298, FUN_1078_1d60, FUN_1078_15b0, FUN_1030_08ca, FUN_1090_2ffe, FUN_1090_2e56, FUN_1040_155a, FUN_1020_0af6, FUN_1028_14c2, FUN_1068_1372, FUN_1070_0c64, FUN_1078_2206, FUN_1090_1308, FUN_1078_278c, FUN_1078_1142, FUN_1078_200e, FUN_1078_2a66, FUN_1090_355a, FUN_1050_0326, FUN_1040_1396, FUN_1078_2d50]

void __stdcall16far FUN_1030_00ca(int param_1,char *param_2)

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
  uStack_4 = 0x10d8;
  if ((DAT_10d8_4fce == '\x02') && (param_1 != 0)) {
    MESSAGEBOX(unaff_CS,0,0xb8,0x10d8,param_2,0x10d8);
  }
  uVar9 = 0x1048;
  local_8 = FUN_1048_54a8(param_2);
  if (local_8 != 0) {
    if (DAT_10d8_3d3a != 0) {
      uVar9 = 0x1040;
      FUN_1040_1faa(DAT_10d8_3d3a);
    }
    puVar7 = (undefined2 *)&DAT_10d8_3d3a;
    puVar6 = (undefined2 *)&DAT_10d8_3d3c;
    for (iVar4 = 0x1d; iVar4 != 0; iVar4 = iVar4 + -1) {
      puVar3 = puVar7;
      puVar7 = puVar7 + 1;
      puVar1 = puVar6;
      puVar6 = puVar6 + 1;
      *puVar3 = *puVar1;
    }
    DAT_10d8_3d74 = local_8;
    local_6 = GETDC(uVar9,DAT_10d8_4a5e);
    if (local_6 == 0) {
      puVar7 = (undefined2 *)&DAT_10d8_4cf2;
      puVar6 = (undefined2 *)&DAT_10d8_4cf4;
      for (iVar4 = 0x1d; iVar4 != 0; iVar4 = iVar4 + -1) {
        puVar3 = puVar7;
        puVar7 = puVar7 + 1;
        puVar1 = puVar6;
        puVar6 = puVar6 + 1;
        *puVar3 = *puVar1;
      }
    }
    else {
      GETCLIENTRECT(0x32f0,local_10,unaff_SS);
      local_a = 0;
      uVar5 = 0xffff;
      pcVar8 = param_2;
      do {
        if (uVar5 == 0) break;
        uVar5 = uVar5 - 1;
        pcVar2 = pcVar8;
        pcVar8 = pcVar8 + 1;
      } while (*pcVar2 != '\0');
      DRAWTEXT(0x32f0,0x450,local_10,unaff_SS,~uVar5 - 1,param_2,0x10d8);
      puVar7 = (undefined2 *)&DAT_10d8_4cf2;
      puVar6 = (undefined2 *)&DAT_10d8_4cf4;
      for (iVar4 = 0x1d; iVar4 != 0; iVar4 = iVar4 + -1) {
        puVar3 = puVar7;
        puVar7 = puVar7 + 1;
        puVar1 = puVar6;
        puVar6 = puVar6 + 1;
        *puVar3 = *puVar1;
      }
      DAT_10d8_4d2c = local_a;
      RELEASEDC(0x32f0,local_6);
    }
    uVar10 = DAT_10d8_4a5e;
    SCROLLWINDOW(0x32f0,0,0,0,0,
                 ((DAT_10d8_49c6 - (local_a / DAT_10d8_423a - DAT_10d8_4dc0)) + -0x1e) *
                 DAT_10d8_423a,0);
    DAT_10d8_4dc0 = 0x1e - DAT_10d8_49c6;
    uVar9 = DAT_10d8_4a5e;
    SETSCROLLPOS(0x32f0,1,DAT_10d8_4dc0,1);
    UPDATEWINDOW(0x32f0,DAT_10d8_4a5e,uVar9,uVar10);
  }
  return;
}


