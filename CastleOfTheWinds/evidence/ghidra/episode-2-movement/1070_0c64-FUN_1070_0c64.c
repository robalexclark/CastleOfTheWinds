// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:0c64; signature and types are provisional.
// Calls: [FUN_1070_1afa, FUN_1070_0756, FUN_1000_1e12, FUN_1070_05cc, FUN_1048_4fd4, FUN_1070_025e, KERNEL::LOCALLOCK, FUN_1040_1afe, USER::UPDATEWINDOW, FUN_1010_0bb8, FUN_1078_48d0, KERNEL::LOCALUNLOCK, FUN_1070_01c6, FUN_1070_06ce, FUN_1088_2290, FUN_1038_0bac, FUN_1070_02e4, FUN_1070_0778, FUN_1078_484a, FUN_1040_031a, FUN_1068_070a, FUN_1038_07d4, FUN_1070_0648, FUN_1070_2914, FUN_1090_1f96, FUN_1070_079a, FUN_1030_0546, FUN_1088_135c, FUN_1070_068a, FUN_1080_1d06, FUN_1068_03e0, FUN_1068_0000, FUN_1070_0668, FUN_1070_0734, FUN_1070_06ac, FUN_1070_0712, FUN_1030_0298, FUN_1020_0ad6, FUN_1030_00ca, FUN_1070_06f0, FUN_1070_1bbe]
// Callers: [FUN_1028_0000]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

void __cdecl16far FUN_1070_0c64(void)

{
  undefined1 uVar1;
  undefined1 uVar2;
  byte bVar3;
  int iVar4;
  int iVar5;
  uint uVar6;
  int iVar7;
  int unaff_BP;
  undefined2 uVar8;
  undefined2 uVar9;
  byte bVar10;
  undefined1 uStack_143;
  undefined1 uStack_13f;
  undefined1 uStack_13b;
  undefined1 uStack_137;
  undefined1 uStack_133;
  undefined1 uStack_12f;
  undefined1 uStack_12b;
  undefined1 uStack_129;
  undefined1 uStack_127;
  undefined1 uStack_125;
  undefined1 uStack_123;
  undefined1 uStack_121;
  undefined1 uStack_11f;
  undefined1 uStack_11d;
  undefined1 uStack_11b;
  undefined1 uStack_119;
  undefined1 uStack_117;
  undefined1 local_116 [256];
  int local_16;
  int local_14;
  int local_12;
  int local_10;
  int local_e;
  int local_c;
  uint local_a;
  char *local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_c = 0;
  local_12 = 0;
  local_14 = 0;
  local_e = 0;
  local_10 = 0;
  local_16 = 1;
  local_8 = (char *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf2);
  uVar8 = 0x1088;
  iVar4 = FUN_1088_2290(*local_8);
  if (((iVar4 == 0xb) && (0 < DAT_10d8_4a34)) &&
     (uVar8 = 0x1070,
     *(char *)((*(byte *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[(byte)local_8[2]] + 4) & 0x7f) +
              0x1a23) == '\0')) {
    return;
  }
  DAT_10d8_023e = 0;
  if (DAT_10d8_0098 == 1) {
    uVar8 = 0x1020;
    FUN_1020_0ad6();
  }
  UPDATEWINDOW(uVar8,DAT_10d8_4fc6);
  local_6 = LOCALLOCK(0x32f0,((undefined2 *)&DAT_10d8_4a66)[(byte)local_8[2]]);
  uVar8 = 0x1088;
  iVar5 = FUN_1088_2290(*local_8);
  iVar4 = local_6;
  if (iVar5 != 0xb) {
    if ((*(byte *)(local_6 + 5) & 0xfc) == 0) goto switchD_1070_17e5_caseD_13;
    uVar8 = 0x1070;
    uVar9 = 0x1070;
    switch(*(byte *)(local_6 + 5) >> 2) {
    case 1:
      FUN_1070_025e();
      uVar8 = uVar9;
      break;
    case 2:
      FUN_1070_02e4();
      uVar8 = uVar9;
      break;
    case 3:
      FUN_1070_0648();
      uVar8 = uVar9;
      break;
    case 4:
      FUN_1070_0668();
      uVar8 = uVar9;
      break;
    case 5:
      FUN_1070_068a();
      uVar8 = uVar9;
      break;
    case 6:
      FUN_1070_06f0();
      uVar8 = uVar9;
      break;
    case 7:
      FUN_1070_06ac();
      uVar8 = uVar9;
      break;
    case 8:
      FUN_1070_05cc();
      uVar8 = uVar9;
      break;
    case 9:
      FUN_1070_0712();
      uVar8 = uVar9;
      break;
    case 10:
      FUN_1070_0734();
      uVar8 = uVar9;
      break;
    case 0xb:
      FUN_1070_06ce();
      uVar8 = uVar9;
      break;
    case 0xc:
      FUN_1070_0756();
      uVar8 = uVar9;
      break;
    case 0xd:
      FUN_1070_0778();
      uVar8 = uVar9;
      break;
    case 0xe:
      FUN_1070_079a();
      uVar8 = uVar9;
      break;
    case 0xf:
      iVar4 = FUN_1038_0bac(DAT_10d8_4e23,DAT_10d8_4e22);
      iVar4 = (DAT_10d8_0096 * 9 + iVar4) * 4;
      uVar2 = *(undefined1 *)(iVar4 + 0x3da4);
      uVar1 = *(undefined1 *)(iVar4 + 0x3da5);
      LOCALUNLOCK(0x1038,((undefined2 *)&DAT_10d8_4a66)[(byte)local_8[2]]);
      uVar9 = 0x1038;
      FUN_1038_07d4(0,uVar1,uVar2);
      goto LAB_1070_18da;
    case 0x10:
      iVar4 = *(int *)(local_6 + 6);
      goto LAB_1070_18e5;
    case 0x11:
      FUN_1070_1bbe(1,*(undefined2 *)(local_6 + 6),DAT_10d8_4fc6);
      goto LAB_1070_18ff;
    case 0x12:
      uVar8 = 0x1030;
      FUN_1030_0298(0,*(undefined2 *)(local_6 + 6));
LAB_1070_18ff:
      *(byte *)(iVar4 + 5) = *(byte *)(iVar4 + 5) & 3;
      *(undefined2 *)(iVar4 + 6) = 0;
      local_8[1] = local_8[1] & 0xfe;
      iVar4 = FUN_1070_1afa(iVar4);
      if (iVar4 != 0) {
        uVar9 = 0x32f0;
        LOCALUNLOCK(uVar8,((undefined2 *)&DAT_10d8_4a66)[(byte)local_8[2]]);
        FUN_1070_01c6(local_8[2]);
        local_8[2] = '\0';
LAB_1070_18da:
        local_16 = 0;
        uVar8 = uVar9;
      }
      break;
    case 0x14:
      iVar4 = (uint)(DAT_10d8_4e24 != '\x18') + *(int *)(local_6 + 6);
      goto LAB_1070_18e5;
    case 0x15:
      FUN_1070_1bbe(2,3,DAT_10d8_4fc6);
      *(uint *)(iVar4 + 4) = *(uint *)(iVar4 + 4) & 0x3ff | 0x5800;
      DAT_10d8_178d = CONCAT11((char)((uint)DAT_10d8_178d >> 8),0x13);
      bVar10 = 10;
      bVar3 = 9;
      goto LAB_1070_17b8;
    case 0x16:
      iVar5 = FUN_1040_1afe(0,8,9);
      if (iVar5 == 0) {
        FUN_1070_1bbe(1,5,DAT_10d8_4fc6);
        *(uint *)(iVar4 + 4) = *(uint *)(iVar4 + 4) & 0x3ff | 0x5c00;
        uVar8 = 0x1040;
        break;
      }
LAB_1070_19ea:
      FUN_1070_1bbe(1,0x1a,DAT_10d8_4fc6);
      uVar8 = 0x1040;
      break;
    case 0x17:
      iVar4 = FUN_1040_1afe(0,8,9);
      if (iVar4 != 0) goto LAB_1070_19ea;
      iVar4 = 0x381;
LAB_1070_18e5:
      FUN_1030_0298(0,iVar4);
      uVar8 = 0x1030;
      break;
    case 0x18:
      FUN_1070_2914();
    }
    goto switchD_1070_17e5_caseD_13;
  }
  bVar10 = local_8[1];
  local_8[1] = local_8[1] & 0xef;
  uVar8 = 0x1000;
  FUN_1000_1e12(*(undefined2 *)((*(byte *)(local_6 + 4) & 0x7f) * 2 + 0x88));
  local_a = *(byte *)(local_6 + 4) & 0x7f;
  uVar9 = 0x1070;
  switch(local_a) {
  case 1:
    if ((bVar10 & 0x10) == 0) {
      uVar6 = FUN_1040_031a(400);
      if (-(DAT_10d8_4df5 - 0x78) < uVar6) {
        local_c = 0x2c8;
        iVar4 = 0;
      }
      else {
        local_c = 0x2c9;
        iVar4 = FUN_1040_031a(6);
        iVar4 = iVar4 + 1;
      }
    }
    else {
      local_c = 0x227;
      iVar4 = FUN_1040_031a(6);
      iVar4 = iVar4 + 1;
      *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    }
    uVar8 = 0x1040;
    if ((iVar4 != 0) && (DAT_10d8_4a2c != 0)) {
      local_14 = 0x159;
      iVar4 = iVar4 >> ((byte)DAT_10d8_4a2c & 0x1f);
    }
    break;
  case 2:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    uVar6 = FUN_1040_031a(0xa0);
    if (uVar6 < DAT_10d8_4df5) {
      local_c = 0x232;
      iVar4 = 0;
    }
    else {
      local_c = 0x231;
      iVar4 = FUN_1040_031a(6);
      iVar4 = iVar4 + 1;
      if ((iVar4 != 0) && (DAT_10d8_4a2c != 0)) {
        local_14 = 0x159;
        iVar4 = iVar4 >> ((byte)DAT_10d8_4a2c & 0x1f);
      }
    }
    uVar8 = 0x1040;
    local_12 = 0x22a;
    break;
  case 3:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    uVar8 = 0x1090;
    FUN_1090_1f96();
    local_c = 0x255;
    iVar4 = local_e;
    break;
  case 4:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    local_c = 0x22c;
    iVar7 = FUN_1040_031a(4);
    iVar4 = *DAT_10d8_4ef0;
    iVar5 = *(int *)(iVar4 + 0xc);
    uVar8 = 0x1010;
    iVar4 = FUN_1010_0bb8(iVar5 << 3,
                          ((*(int *)(iVar4 + 0xe) << 1 | (uint)(iVar5 < 0)) << 1 |
                          (uint)(iVar5 << 1 < 0)) << 1 | (uint)(iVar5 << 2 < 0),
                          *(undefined2 *)(iVar4 + 0x14),*(undefined2 *)(iVar4 + 0x16));
    iVar4 = iVar4 + iVar7;
    break;
  case 5:
    uVar6 = FUN_1040_031a(100);
    if (uVar6 < DAT_10d8_4df5) {
      local_c = 0x232;
      iVar4 = 0;
    }
    else {
      local_c = 0x231;
      iVar4 = FUN_1040_031a(10);
      iVar4 = iVar4 + 1;
      if ((iVar4 != 0) && (DAT_10d8_4a2c != 0)) {
        local_14 = 0x159;
        iVar4 = iVar4 >> ((byte)DAT_10d8_4a2c & 0x1f);
      }
    }
    uVar8 = 0x1040;
    local_12 = 0x22b;
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if (*local_8 == '\"') {
      uVar9 = CONCAT11((char)((uint)*(undefined2 *)local_8 >> 8),0x23);
    }
    else {
      if ((char)*(undefined2 *)local_8 == '=') {
        uVar2 = 0x3e;
      }
      else {
        uVar2 = 0xa2;
      }
      uStack_117 = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
      uVar9 = CONCAT11(uStack_117,uVar2);
    }
    *(undefined2 *)local_8 = uVar9;
    goto LAB_1070_0f2a;
  case 6:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    uVar6 = FUN_1040_031a(0x8c);
    if (uVar6 < DAT_10d8_4df5) {
      iVar5 = 0x232;
      iVar4 = 0;
    }
    else {
      iVar5 = 0x231;
      iVar4 = FUN_1040_031a(4);
      iVar4 = iVar4 + 1;
    }
    uVar8 = 0x1040;
    local_12 = 0x22f;
    local_c = iVar5;
    break;
  case 7:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    uVar6 = FUN_1040_031a(0xa0);
    if (uVar6 < DAT_10d8_4df5) {
      local_c = 0x232;
      iVar4 = 0;
    }
    else {
      local_c = 0x231;
      iVar4 = FUN_1040_031a(10);
      iVar4 = iVar4 + 1;
      if ((iVar4 != 0) && (DAT_10d8_4a2c != 0)) {
        local_14 = 0x159;
        iVar4 = iVar4 >> ((byte)DAT_10d8_4a2c & 0x1f);
      }
    }
    uVar8 = 0x1040;
    local_12 = 0x229;
    break;
  case 8:
    local_c = 0x228;
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    uVar8 = 0x1078;
    iVar4 = FUN_1078_48d0(1);
    if (iVar4 == 0) {
      uVar8 = 0x1040;
      iVar4 = FUN_1040_031a(10);
      iVar4 = iVar4 + 1;
    }
    else {
      local_14 = 0x159;
      iVar4 = local_e;
    }
    if (_DAT_10d8_4a1e != 0) {
      local_14 = 0x159;
      iVar4 = iVar4 >> ((byte)_DAT_10d8_4a1e & 0x1f);
    }
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if ((char)*(undefined2 *)local_8 == '\"') {
      uVar2 = 0x24;
    }
    else {
      uVar2 = 0x3f;
    }
    uStack_119 = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
    uVar9 = CONCAT11(uStack_119,uVar2);
    goto LAB_1070_1023;
  case 9:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    local_c = 0x22e;
    uVar8 = 0x1078;
    iVar4 = FUN_1078_48d0(3);
    if (iVar4 == 0) {
      uVar8 = 0x1040;
      iVar4 = FUN_1040_031a(10);
    }
    else {
      local_14 = 0x159;
      iVar4 = local_e;
    }
    break;
  case 10:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    local_c = 0x230;
    uVar8 = 0x1040;
    iVar4 = FUN_1040_031a(10);
    iVar4 = iVar4 + 1;
    if (DAT_10d8_4a32 != 0) {
      local_14 = 0x159;
      iVar4 = iVar4 >> ((byte)DAT_10d8_4a32 & 0x1f);
    }
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if ((char)*(undefined2 *)local_8 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_11b = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
    uVar9 = CONCAT11(uStack_11b,uVar2);
    goto LAB_1070_1023;
  case 0xb:
    iVar4 = 1;
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    if (DAT_10d8_0096 != 0x1a) {
      uVar9 = 0x1040;
      iVar5 = FUN_1040_031a(2);
      if ((iVar5 != 0) && (iVar4 = 2, DAT_10d8_0096 != 0x19)) {
        uVar9 = 0x1040;
        iVar5 = FUN_1040_031a(2);
        if (iVar5 != 0) {
          iVar4 = 3;
        }
      }
    }
    LOCALUNLOCK(uVar9,((undefined2 *)&DAT_10d8_4a66)[(byte)local_8[2]]);
    iVar4 = iVar4 + DAT_10d8_0096;
    uVar9 = 0xffff;
    goto LAB_1070_14b3;
  case 0xc:
    FUN_1030_0298(0,0x22d);
    uVar8 = 0x1068;
    FUN_1068_070a(0,0,0,0,600,0x8f);
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    iVar4 = local_e;
    break;
  case 0xd:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    local_c = 0x22d;
    FUN_1068_03e0(0,0,1,0x20,*(int *)(DAT_10d8_0096 * 0x24 + 0x3d98) * 3,0x40c);
    uVar8 = 0x1030;
    FUN_1030_0546(0);
    iVar4 = local_e;
    break;
  case 0xe:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    uVar8 = 0x22d;
    goto LAB_1070_12e0;
  case 0xf:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    FUN_1030_0298(0,0x230);
    local_c = 0x231;
    local_12 = 0x172;
    uVar8 = 0x1078;
    iVar4 = FUN_1078_48d0(1);
    if (iVar4 == 0) {
      uVar8 = 0x1040;
      iVar4 = FUN_1040_031a(10);
    }
    else {
      local_14 = 0x159;
      iVar4 = local_e;
    }
    if (_DAT_10d8_4a1e != 0) {
      local_14 = 0x159;
      iVar4 = iVar4 >> ((byte)_DAT_10d8_4a1e & 0x1f);
    }
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if ((char)*(undefined2 *)local_8 == '\"') {
      uVar2 = 0x24;
    }
    else {
      uVar2 = 0x3f;
    }
    uStack_11d = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
    uVar9 = CONCAT11(uStack_11d,uVar2);
    goto LAB_1070_1023;
  case 0x10:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    FUN_1030_0298(0,0x230);
    local_c = 0x231;
    local_12 = 0x175;
    uVar8 = 0x1078;
    iVar4 = FUN_1078_48d0(4);
    if (iVar4 == 0) {
      uVar8 = 0x1040;
      iVar4 = FUN_1040_031a(10);
    }
    else {
      local_14 = 0x159;
      iVar4 = local_e;
    }
    if (DAT_10d8_4a22 != 0) {
      local_14 = 0x159;
      iVar4 = iVar4 >> ((byte)DAT_10d8_4a22 & 0x1f);
    }
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if ((char)*(undefined2 *)local_8 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_11f = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
    uVar9 = CONCAT11(uStack_11f,uVar2);
    goto LAB_1070_1023;
  case 0x11:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    FUN_1030_0298(0,0x230);
    local_c = 0x231;
    local_12 = 0x173;
    uVar8 = 0x1078;
    iVar4 = FUN_1078_48d0(2);
    if (iVar4 == 0) {
      uVar8 = 0x1040;
      iVar4 = FUN_1040_031a(10);
    }
    else {
      local_14 = 0x159;
      iVar4 = local_e;
    }
    if (DAT_10d8_4a20 != 0) {
      local_14 = 0x159;
      iVar4 = iVar4 >> ((byte)DAT_10d8_4a20 & 0x1f);
    }
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if ((char)*(undefined2 *)local_8 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_121 = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
    uVar9 = CONCAT11(uStack_121,uVar2);
    goto LAB_1070_1023;
  case 0x12:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    uVar8 = 0x230;
LAB_1070_12e0:
    FUN_1030_0298(0,uVar8);
    FUN_1068_070a(0,0,0,0,0x32,0x40);
    uVar8 = 0x1068;
    FUN_1068_0000(0,0,0xffce,0x40,0x1e,(undefined2 *)&DAT_10d8_4dec,(undefined2 *)&DAT_10d8_4f1e);
    iVar4 = local_e;
    if ((*(byte *)(local_6 + 4) & 0x7f) != 0xe) {
      *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
      if ((char)*(undefined2 *)local_8 == '\"') {
        uVar2 = 0x25;
      }
      else {
        uVar2 = 0x40;
      }
      uStack_123 = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
      uVar9 = CONCAT11(uStack_123,uVar2);
      goto LAB_1070_13ef;
    }
    break;
  case 0x13:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    local_c = 0x230;
    iVar5 = FUN_1040_031a(10);
    uVar8 = 0x1040;
    iVar4 = FUN_1040_031a(10);
    iVar4 = iVar4 + iVar5;
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if ((char)*(undefined2 *)local_8 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_125 = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
    uVar9 = CONCAT11(uStack_125,uVar2);
LAB_1070_1023:
    *(undefined2 *)local_8 = uVar9;
LAB_1070_0f2a:
    local_8[1] = local_8[1] & 0xfe;
    local_10 = 1;
    break;
  case 0x14:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    uVar8 = 0x1030;
    FUN_1030_0298(0,0x230);
    if (DAT_10d8_4e06 != 0) {
      uVar9 = 0xc;
      iVar4 = FUN_1040_031a(DAT_10d8_4e06 / 2);
      uVar8 = 0x1068;
      FUN_1068_070a(0,1,0,0,iVar4 + 1,uVar9);
    }
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if ((char)*(undefined2 *)local_8 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_127 = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
    uVar9 = CONCAT11(uStack_127,uVar2);
    goto LAB_1070_13ef;
  case 0x15:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    iVar5 = FUN_1040_031a(4);
    FUN_1030_0298(0,0x230);
    iVar4 = iVar5 + 4;
    iVar7 = FUN_1040_031a(10);
    FUN_1068_070a(0,1,2,0,iVar7 + 10,iVar4);
    FUN_1048_4fd4(0,0,0,iVar5 + 0x191,0x28f,0x33,local_116);
    uVar8 = 0x1030;
    FUN_1030_00ca(0,local_116);
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if ((char)*(undefined2 *)local_8 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_129 = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
    uVar9 = CONCAT11(uStack_129,uVar2);
LAB_1070_13ef:
    *(undefined2 *)local_8 = uVar9;
    local_8[1] = local_8[1] & 0xfe;
    local_10 = 1;
    iVar4 = local_e;
    break;
  case 0x16:
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) | 0x80;
    LOCALUNLOCK(0x1070,((undefined2 *)&DAT_10d8_4a66)[(byte)local_8[2]]);
    iVar4 = DAT_10d8_0096 + 1;
    uVar9 = 4;
LAB_1070_14b3:
    local_16 = 0;
    uVar8 = 0x1038;
    FUN_1038_07d4(0,uVar9,iVar4);
    local_c = 0x233;
    iVar4 = local_e;
    break;
  case 0x17:
    iVar4 = ((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3;
    uVar8 = *(undefined2 *)(iVar4 + 0xaa9);
    if ((char)uVar8 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_12b = (undefined1)((uint)uVar8 >> 8);
    *(undefined2 *)(iVar4 + 0xaa9) = CONCAT11(uStack_12b,uVar2);
    FUN_1080_1d06(1,0x81,0xf,DAT_10d8_4e23 - 3,DAT_10d8_4e22 - 3);
    iVar4 = ((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3;
    uVar8 = *(undefined2 *)(iVar4 + 0xaaf);
    if ((char)uVar8 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_12f = (undefined1)((uint)uVar8 >> 8);
    *(undefined2 *)(iVar4 + 0xaaf) = CONCAT11(uStack_12f,uVar2);
    FUN_1080_1d06(1,0x7e,0xf,DAT_10d8_4e23 - 1,DAT_10d8_4e22 - 3);
    iVar4 = ((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3;
    uVar8 = *(undefined2 *)(iVar4 + 0xab5);
    if ((char)uVar8 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_133 = (undefined1)((uint)uVar8 >> 8);
    *(undefined2 *)(iVar4 + 0xab5) = CONCAT11(uStack_133,uVar2);
    FUN_1080_1d06(1,0x81,0xf,DAT_10d8_4e23 + 1,DAT_10d8_4e22 - 3);
    iVar4 = ((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3;
    uVar8 = *(undefined2 *)(iVar4 + 0xf2f);
    if ((char)uVar8 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_137 = (undefined1)((uint)uVar8 >> 8);
    *(undefined2 *)(iVar4 + 0xf2f) = CONCAT11(uStack_137,uVar2);
    FUN_1080_1d06(1,0x7e,0xf,DAT_10d8_4e23 - 1,DAT_10d8_4e22 + 3);
    iVar4 = ((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3;
    uVar8 = *(undefined2 *)(iVar4 + 0xf35);
    if ((char)uVar8 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_13b = (undefined1)((uint)uVar8 >> 8);
    *(undefined2 *)(iVar4 + 0xf35) = CONCAT11(uStack_13b,uVar2);
    FUN_1080_1d06(1,0x81,0xf,DAT_10d8_4e23 + 1,DAT_10d8_4e22 + 3);
    iVar4 = ((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3;
    uVar8 = *(undefined2 *)(iVar4 + 0xf3b);
    if ((char)uVar8 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_13f = (undefined1)((uint)uVar8 >> 8);
    *(undefined2 *)(iVar4 + 0xf3b) = CONCAT11(uStack_13f,uVar2);
    uVar8 = 0x1080;
    FUN_1080_1d06(1,0x7e,0xf,DAT_10d8_4e23 + 3,DAT_10d8_4e22 + 3);
    *(byte *)(local_6 + 4) = *(byte *)(local_6 + 4) & 0x80;
    if ((char)*(undefined2 *)local_8 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_143 = (undefined1)((uint)*(undefined2 *)local_8 >> 8);
    *(uint *)local_8 = CONCAT11(uStack_143,uVar2);
    local_8[1] = local_8[1] & 0xfe;
    local_10 = 1;
    local_c = 0x3f9;
    iVar4 = local_e;
    break;
  default:
    goto switchD_1070_17e5_caseD_13;
  }
  if (local_12 == 0) {
    if (local_c != 0) {
      uVar8 = 0x1030;
      FUN_1030_0298(0,local_c);
    }
  }
  else {
    FUN_1048_4fd4(0,0,0,local_12,local_c,0x2e,local_116);
    uVar8 = 0x1030;
    FUN_1030_00ca(0,local_116);
  }
  if (local_14 != 0) {
    uVar8 = 0x1030;
    FUN_1030_0298(0,local_14);
  }
  if (iVar4 != 0) {
    uVar8 = 0x1078;
    FUN_1078_484a(*(undefined2 *)(local_a * 2 + 0x34c),iVar4);
  }
  if (local_10 != 0) {
    iVar4 = FUN_1070_1afa(local_6);
    bVar10 = DAT_10d8_4e22;
    bVar3 = DAT_10d8_4e23;
    if (iVar4 != 0) {
      LOCALUNLOCK(uVar8,((undefined2 *)&DAT_10d8_4a66)[(byte)local_8[2]]);
      FUN_1070_01c6(local_8[2]);
      local_8[2] = '\0';
      local_16 = 0;
      bVar10 = DAT_10d8_4e22;
      bVar3 = DAT_10d8_4e23;
    }
LAB_1070_17b8:
    FUN_1088_135c(0,bVar3,bVar10);
    uVar8 = 0x1088;
  }
switchD_1070_17e5_caseD_13:
  if (local_16 != 0) {
    LOCALUNLOCK(uVar8,((undefined2 *)&DAT_10d8_4a66)[(byte)local_8[2]]);
  }
  return;
}


