// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:0b70; signature and types are provisional.
// Calls: [FUN_1088_1a2a, FUN_1080_03e0, KERNEL::LOCALLOCK, FUN_1088_06c2, FUN_1080_070a, FUN_1088_06a0, FUN_1058_0f56, FUN_1048_00ca, FUN_1088_1aee, FUN_1088_0196, FUN_1000_1e2e, FUN_1048_057e, FUN_10a0_2210, FUN_1050_097a, FUN_1050_0494, FUN_1098_12a6, KERNEL::LOCALUNLOCK, FUN_10a8_1f96, FUN_1088_063a, FUN_1080_0000, FUN_1088_065c, FUN_1058_1d72, FUN_1090_268a, FUN_1088_022e, FUN_1088_06e2, FUN_10a0_1326, FUN_1088_02b4, FUN_1088_0618, FUN_1090_2710, FUN_1060_4d72, FUN_1088_059c, FUN_1010_0bb8, USER::UPDATEWINDOW, FUN_1058_0314, FUN_1048_0298, FUN_1088_067e, FUN_1038_0ad6]
// Callers: [FUN_1040_0000]

void __cdecl16far FUN_1088_0b70(void)

{
  byte bVar1;
  undefined1 uVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  int iVar6;
  int unaff_BP;
  undefined2 uVar7;
  undefined2 uVar8;
  bool bVar9;
  char *pcVar10;
  char *pcVar11;
  undefined1 uStack_145;
  undefined1 uStack_141;
  undefined1 uStack_13d;
  undefined1 uStack_139;
  undefined1 uStack_135;
  undefined1 uStack_131;
  undefined1 uStack_12d;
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
  char local_118 [256];
  int local_18;
  int local_16;
  int local_14;
  byte *local_12;
  int local_10;
  int local_e;
  int local_c;
  char *local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_c = 0;
  local_14 = 0;
  local_16 = 0;
  local_e = 0;
  local_10 = 0;
  local_18 = 1;
  local_12 = (byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce2);
  uVar7 = 0x10a0;
  iVar3 = FUN_10a0_2210(*local_12);
  if (((iVar3 == 0xb) && (0 < DAT_10f8_492e)) &&
     (uVar7 = 0x1088,
     *(char *)((*(byte *)(*(int *)((undefined2 *)&DAT_10f8_4960)[local_12[2]] + 4) & 0x7f) + 0x18f8)
     == '\0')) {
    return;
  }
  DAT_10f8_0330 = 0;
  if (DAT_10f8_0098 == 1) {
    uVar7 = 0x1038;
    FUN_1038_0ad6();
  }
  UPDATEWINDOW(uVar7,DAT_10f8_4eae);
  local_a = (char *)LOCALLOCK(0x2cf0,((undefined2 *)&DAT_10f8_4960)[local_12[2]]);
  pcVar11 = (char *)(uint)*local_12;
  uVar7 = 0x10a0;
  iVar3 = FUN_10a0_2210(pcVar11);
  pcVar10 = local_a;
  if (iVar3 != 0xb) {
    if ((local_a[5] & 0xfcU) == 0) goto switchD_1088_1713_caseD_b;
    uVar7 = 0x1088;
    uVar8 = 0x1088;
    switch((byte)local_a[5] >> 2) {
    case 1:
      pcVar11 = (char *)0x1088;
      FUN_1088_022e();
      uVar7 = uVar8;
      break;
    case 2:
      pcVar11 = (char *)0x1088;
      FUN_1088_02b4();
      uVar7 = uVar8;
      break;
    case 3:
      pcVar11 = (char *)0x1088;
      FUN_1088_06c2();
      uVar7 = uVar8;
      break;
    case 4:
      pcVar11 = (char *)0x1088;
      FUN_1088_065c();
      uVar7 = uVar8;
      break;
    case 5:
      pcVar11 = (char *)0x1088;
      FUN_1088_059c();
      uVar7 = uVar8;
      break;
    case 6:
      pcVar11 = (char *)0x1088;
      FUN_1088_06e2();
      uVar7 = uVar8;
      break;
    case 8:
      pcVar11 = *(char **)(local_a + 6);
      FUN_1048_0298(0,pcVar11);
      uVar7 = 0x1048;
      break;
    case 9:
      FUN_1088_1aee(1,*(undefined2 *)(local_a + 6),DAT_10f8_4eae);
      goto LAB_1088_1799;
    case 10:
      uVar7 = 0x1048;
      FUN_1048_0298(0,*(undefined2 *)(local_a + 6));
LAB_1088_1799:
      pcVar10[5] = pcVar10[5] & 3;
      (pcVar10 + 6)[0] = '\0';
      (pcVar10 + 6)[1] = '\0';
      local_12[1] = local_12[1] & 0xfe;
      iVar3 = FUN_1088_1a2a(pcVar10);
      pcVar11 = pcVar10;
      if (iVar3 != 0) {
        pcVar11 = (char *)((undefined2 *)&DAT_10f8_4960)[local_12[2]];
        uVar8 = 0x2cf0;
        LOCALUNLOCK(uVar7,pcVar11);
        FUN_1088_0196(local_12[2]);
        local_12[2] = 0;
LAB_1088_18d0:
        local_18 = 0;
        uVar7 = uVar8;
      }
      break;
    case 0xd:
      pcVar11 = *(char **)(local_a + 6);
      FUN_1048_0298(0,pcVar11);
      *(uint *)(pcVar10 + 4) = *(uint *)(pcVar10 + 4) & 0x3ff | 0x3800;
      (pcVar10 + 6)[0] = '\0';
      (pcVar10 + 6)[1] = '\0';
      uVar7 = 0x1048;
      break;
    case 0xf:
      pcVar11 = (char *)0x1088;
      FUN_1088_0618();
      uVar7 = uVar8;
      break;
    case 0x10:
      pcVar11 = (char *)0x1088;
      FUN_1088_063a();
      uVar7 = uVar8;
      break;
    case 0x11:
      pcVar11 = (char *)0x1088;
      FUN_1088_067e();
      uVar7 = uVar8;
      break;
    case 0x12:
      pcVar11 = (char *)0x1088;
      FUN_1088_06a0();
      break;
    case 0x13:
      if (*(int *)(local_a + 6) == 0x36b) {
        bVar9 = 0xd0ff < DAT_10f8_3cfa;
        DAT_10f8_3cfa = DAT_10f8_3cfa + 0x2f00;
        DAT_10f8_3cfc = DAT_10f8_3cfc + 0xd + (uint)bVar9;
        DAT_10f8_4c52 = DAT_10f8_4c52 + '\x01';
        iVar3 = 0x18;
        do {
          FUN_1058_0f56();
          if (DAT_10f8_4d00 < DAT_10f8_4d02) {
            DAT_10f8_4d00 = DAT_10f8_4d00 + 1;
            FUN_1048_057e(1);
          }
          iVar3 = iVar3 + -1;
        } while (iVar3 != 0);
        DAT_10f8_4cfc = DAT_10f8_4cfe;
        FUN_1058_1d72(0,0x157,*(undefined2 *)(pcVar10 + 6),DAT_10f8_4eae);
      }
      else {
        FUN_1048_0298(0,*(undefined2 *)(local_a + 6));
      }
    case 7:
      iVar3 = FUN_1050_097a(DAT_10f8_4d1d,DAT_10f8_4d1c);
      iVar3 = (DAT_10f8_0096 * 9 + iVar3) * 4;
      local_6 = (uint)*(byte *)(iVar3 + 0x3d94);
      uVar2 = *(undefined1 *)(iVar3 + 0x3d95);
      pcVar11 = (char *)((undefined2 *)&DAT_10f8_4960)[local_12[2]];
      LOCALUNLOCK(0x1050,pcVar11);
      uVar8 = 0x1050;
      FUN_1050_0494(0,uVar2,local_6);
      goto LAB_1088_18d0;
    }
    goto switchD_1088_1713_caseD_b;
  }
  bVar1 = local_12[1];
  local_12[1] = local_12[1] & 0xef;
  pcVar11 = (char *)*(undefined2 *)(((byte)local_a[4] & 0x7f) * 2 + 0x78);
  uVar7 = 0x1000;
  FUN_1000_1e2e(pcVar11);
  local_8 = (byte)local_a[4] & 0x7f;
  uVar8 = 0x1088;
  switch(local_8) {
  case 1:
    if ((bVar1 & 0x10) == 0) {
      pcVar11 = (char *)s_Victorious_this_day___d__d__d_10f8_017b + 0x15;
      uVar4 = FUN_1058_0314(400);
      if (-(DAT_10f8_4cef - 0x78) < uVar4) {
        local_c = 0x2c8;
        local_e = 0;
      }
      else {
        local_c = 0x2c9;
        pcVar11 = (char *)0x6;
        local_e = FUN_1058_0314(6);
        local_e = local_e + 1;
      }
    }
    else {
      local_c = 0x227;
      pcVar11 = (char *)0x6;
      local_e = FUN_1058_0314(6);
      local_e = local_e + 1;
      local_a[4] = local_a[4] | 0x80;
    }
    uVar7 = 0x1058;
    if ((local_e != 0) && (local_6 = DAT_10f8_4926, DAT_10f8_4926 != 0)) {
      local_16 = 0x159;
      local_6._0_1_ = (byte)DAT_10f8_4926;
      local_e = local_e >> ((byte)local_6 & 0x1f);
      goto LAB_1088_0d18;
    }
    break;
  case 2:
    local_a[4] = local_a[4] | 0x80;
    pcVar11 = (char *)&DAT_10f8_00a0;
    uVar4 = FUN_1058_0314(0xa0);
    if (uVar4 < DAT_10f8_4cef) {
      local_c = 0x232;
      local_e = 0;
    }
    else {
      local_c = 0x231;
      pcVar11 = (char *)0x6;
      local_e = FUN_1058_0314(6);
      local_e = local_e + 1;
      if ((local_e != 0) && (local_6 = DAT_10f8_4926, DAT_10f8_4926 != 0)) {
        local_16 = 0x159;
        local_6._0_1_ = (byte)DAT_10f8_4926;
        local_e = local_e >> ((byte)local_6 & 0x1f);
      }
    }
    local_14 = 0x22a;
LAB_1088_0d18:
    uVar7 = 0x1058;
    break;
  case 3:
    local_a[4] = local_a[4] | 0x80;
    pcVar11 = (char *)0x1088;
    uVar7 = 0x10a8;
    FUN_10a8_1f96();
    local_c = 0x255;
    break;
  case 4:
    local_a[4] = local_a[4] | 0x80;
    local_c = 0x22c;
    iVar6 = FUN_1058_0314(4);
    iVar3 = *DAT_10f8_4dea;
    pcVar11 = (char *)*(undefined2 *)(iVar3 + 0x16);
    iVar5 = *(int *)(iVar3 + 0xc);
    uVar7 = 0x1010;
    local_e = FUN_1010_0bb8(iVar5 << 3,
                            ((*(int *)(iVar3 + 0xe) << 1 | (uint)(iVar5 < 0)) << 1 |
                            (uint)(iVar5 << 1 < 0)) << 1 | (uint)(iVar5 << 2 < 0),
                            *(undefined2 *)(iVar3 + 0x14),pcVar11);
    local_e = iVar6 + local_e;
    break;
  case 5:
    pcVar11 = (char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x54;
    uVar4 = FUN_1058_0314(100);
    if (uVar4 < DAT_10f8_4cef) {
      local_c = 0x232;
      local_e = 0;
    }
    else {
      local_c = 0x231;
      pcVar11 = (char *)0xa;
      local_e = FUN_1058_0314(10);
      local_e = local_e + 1;
      if ((local_e != 0) && (local_6 = DAT_10f8_4926, DAT_10f8_4926 != 0)) {
        local_16 = 0x159;
        local_6._0_1_ = (byte)DAT_10f8_4926;
        local_e = local_e >> ((byte)local_6 & 0x1f);
      }
    }
    uVar7 = 0x1058;
    local_14 = 0x22b;
    local_a[4] = local_a[4] & 0x80;
    if (*local_12 == 0x22) {
      uVar8 = CONCAT11((char)((uint)*(undefined2 *)local_12 >> 8),0x23);
    }
    else {
      if ((char)*(undefined2 *)local_12 == '=') {
        uVar2 = 0x3e;
      }
      else {
        uVar2 = 0xa2;
      }
      uStack_119 = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
      uVar8 = CONCAT11(uStack_119,uVar2);
    }
    *(undefined2 *)local_12 = uVar8;
    goto LAB_1088_0e48;
  case 6:
    local_a[4] = local_a[4] | 0x80;
    pcVar11 = (char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x7c;
    uVar4 = FUN_1058_0314(0x8c);
    if (uVar4 < DAT_10f8_4cef) {
      iVar3 = 0x232;
      local_e = 0;
    }
    else {
      iVar3 = 0x231;
      pcVar11 = (char *)0x4;
      local_e = FUN_1058_0314(4);
      local_e = local_e + 1;
    }
    uVar7 = 0x1058;
    local_14 = 0x22f;
    local_c = iVar3;
    break;
  case 7:
    local_a[4] = local_a[4] | 0x80;
    pcVar11 = (char *)&DAT_10f8_00a0;
    uVar4 = FUN_1058_0314(0xa0);
    if (uVar4 < DAT_10f8_4cef) {
      local_c = 0x232;
      local_e = 0;
    }
    else {
      local_c = 0x231;
      pcVar11 = (char *)0xa;
      local_e = FUN_1058_0314(10);
      local_e = local_e + 1;
      if ((local_e != 0) && (DAT_10f8_4926 != 0)) {
        local_16 = 0x159;
        local_e = local_e >> ((byte)DAT_10f8_4926 & 0x1f);
      }
    }
    uVar7 = 0x1058;
    local_14 = 0x229;
    break;
  case 8:
    local_c = 0x228;
    local_a[4] = local_a[4] | 0x80;
    pcVar11 = (char *)((int)(undefined2 *)&DAT_10f8_0000 + 1);
    uVar7 = 0x1090;
    iVar3 = FUN_1090_2710(1);
    if (iVar3 == 0) {
      pcVar11 = (char *)0xa;
      uVar7 = 0x1058;
      local_e = FUN_1058_0314(10);
      local_e = local_e + 1;
    }
    else {
      local_16 = 0x159;
    }
    if (DAT_10f8_4918 != 0) {
      local_16 = 0x159;
      local_e = local_e >> ((byte)DAT_10f8_4918 & 0x1f);
    }
    local_a[4] = local_a[4] & 0x80;
    if ((char)*(undefined2 *)local_12 == '\"') {
      uVar2 = 0x24;
    }
    else {
      uVar2 = 0x3f;
    }
    uStack_11b = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
    uVar8 = CONCAT11(uStack_11b,uVar2);
    goto LAB_1088_0f49;
  case 9:
    local_a[4] = local_a[4] | 0x80;
    local_c = 0x22e;
    pcVar11 = (char *)0x3;
    uVar7 = 0x1090;
    iVar3 = FUN_1090_2710(3);
    if (iVar3 == 0) {
      pcVar11 = (char *)0xa;
      uVar7 = 0x1058;
      local_e = FUN_1058_0314(10);
    }
    else {
      local_16 = 0x159;
    }
    break;
  case 10:
    local_a[4] = local_a[4] | 0x80;
    local_c = 0x230;
    pcVar11 = (char *)0xa;
    uVar7 = 0x1058;
    local_e = FUN_1058_0314(10);
    local_e = local_e + 1;
    if (DAT_10f8_492c != 0) {
      local_16 = 0x159;
      local_e = local_e >> ((byte)DAT_10f8_492c & 0x1f);
    }
    local_a[4] = local_a[4] & 0x80;
    if ((char)*(undefined2 *)local_12 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_11d = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
    uVar8 = CONCAT11(uStack_11d,uVar2);
    goto LAB_1088_0f49;
  case 0xb:
    iVar3 = 1;
    local_a[4] = local_a[4] | 0x80;
    if ((DAT_10f8_0096 != 5) && (DAT_10f8_0096 != 0x13)) {
      uVar8 = 0x1058;
      iVar5 = FUN_1058_0314(2);
      if ((iVar5 != 0) && ((iVar3 = 2, DAT_10f8_0096 != 4 && (DAT_10f8_0096 != 0x12)))) {
        uVar8 = 0x1058;
        iVar5 = FUN_1058_0314(2);
        if (iVar5 != 0) {
          iVar3 = 3;
        }
      }
    }
    pcVar11 = (char *)((undefined2 *)&DAT_10f8_4960)[local_12[2]];
    LOCALUNLOCK(uVar8,pcVar11);
    iVar3 = iVar3 + DAT_10f8_0096;
    uVar8 = 0xffff;
    goto LAB_1088_1037;
  case 0xc:
    FUN_1048_0298(0,0x22d);
    pcVar11 = (char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x7f;
    uVar7 = 0x1080;
    FUN_1080_070a(0,0,0,0,600,0x8f);
    local_a[4] = local_a[4] | 0x80;
    break;
  case 0xd:
    local_a[4] = local_a[4] | 0x80;
    local_c = 0x22d;
    FUN_1080_03e0(0,0,1,0x20,*(int *)(DAT_10f8_0096 * 0x24 + 0x3d88) * 3,0x504);
    pcVar11 = (char *)0x0;
    uVar7 = 0x1048;
    FUN_1048_057e(0);
    break;
  case 0xe:
    local_a[4] = local_a[4] | 0x80;
    uVar7 = 0x22d;
    goto LAB_1088_1226;
  case 0xf:
    local_a[4] = local_a[4] | 0x80;
    FUN_1048_0298(0,0x230);
    local_c = 0x231;
    local_14 = 0x172;
    pcVar11 = (char *)((int)(undefined2 *)&DAT_10f8_0000 + 1);
    uVar7 = 0x1090;
    iVar3 = FUN_1090_2710(1);
    if (iVar3 == 0) {
      pcVar11 = (char *)0xa;
      uVar7 = 0x1058;
      local_e = FUN_1058_0314(10);
    }
    else {
      local_16 = 0x159;
    }
    if (DAT_10f8_4918 != 0) {
      local_16 = 0x159;
      local_e = local_e >> ((byte)DAT_10f8_4918 & 0x1f);
    }
    local_a[4] = local_a[4] & 0x80;
    if ((char)*(undefined2 *)local_12 == '\"') {
      uVar2 = 0x24;
    }
    else {
      uVar2 = 0x3f;
    }
    uStack_11f = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
    uVar8 = CONCAT11(uStack_11f,uVar2);
    goto LAB_1088_0f49;
  case 0x10:
    local_a[4] = local_a[4] | 0x80;
    FUN_1048_0298(0,0x230);
    local_c = 0x231;
    local_14 = 0x175;
    pcVar11 = (char *)0x4;
    uVar7 = 0x1090;
    iVar3 = FUN_1090_2710(4);
    if (iVar3 == 0) {
      pcVar11 = (char *)0xa;
      uVar7 = 0x1058;
      local_e = FUN_1058_0314(10);
    }
    else {
      local_16 = 0x159;
    }
    if (DAT_10f8_491c != 0) {
      local_16 = 0x159;
      local_e = local_e >> ((byte)DAT_10f8_491c & 0x1f);
    }
    local_a[4] = local_a[4] & 0x80;
    if ((char)*(undefined2 *)local_12 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_121 = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
    uVar8 = CONCAT11(uStack_121,uVar2);
    goto LAB_1088_0f49;
  case 0x11:
    local_a[4] = local_a[4] | 0x80;
    FUN_1048_0298(0,0x230);
    local_c = 0x231;
    local_14 = 0x173;
    pcVar11 = (char *)0x2;
    uVar7 = 0x1090;
    iVar3 = FUN_1090_2710(2);
    if (iVar3 == 0) {
      pcVar11 = (char *)0xa;
      uVar7 = 0x1058;
      local_e = FUN_1058_0314(10);
    }
    else {
      local_16 = 0x159;
    }
    if (DAT_10f8_491a != 0) {
      local_16 = 0x159;
      local_e = local_e >> ((byte)DAT_10f8_491a & 0x1f);
    }
    local_a[4] = local_a[4] & 0x80;
    if ((char)*(undefined2 *)local_12 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_123 = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
    uVar8 = CONCAT11(uStack_123,uVar2);
    goto LAB_1088_0f49;
  case 0x12:
    local_a[4] = local_a[4] | 0x80;
    uVar7 = 0x230;
LAB_1088_1226:
    FUN_1048_0298(0,uVar7);
    FUN_1080_070a(0,0,0,0,0x32,0x40);
    pcVar11 = (char *)&DAT_10f8_4e1e;
    uVar7 = 0x1080;
    FUN_1080_0000(0,0,0xffce,0x40,0x1e,(undefined2 *)&DAT_10f8_4ce6,(undefined2 *)&DAT_10f8_4e1e);
    if ((local_a[4] & 0x7fU) != 0xe) {
      local_a[4] = local_a[4] & 0x80;
      if ((char)*(undefined2 *)local_12 == '\"') {
        uVar2 = 0x25;
      }
      else {
        uVar2 = 0x40;
      }
      uStack_125 = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
      uVar8 = CONCAT11(uStack_125,uVar2);
      goto LAB_1088_0f49;
    }
    break;
  case 0x13:
    local_a[4] = local_a[4] | 0x80;
    local_c = 0x230;
    iVar3 = FUN_1058_0314(10);
    pcVar11 = (char *)0xa;
    uVar7 = 0x1058;
    local_e = FUN_1058_0314(10);
    local_e = iVar3 + local_e;
    local_a[4] = local_a[4] & 0x80;
    if ((char)*(undefined2 *)local_12 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_127 = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
    uVar8 = CONCAT11(uStack_127,uVar2);
    goto LAB_1088_0f49;
  case 0x14:
    local_a[4] = local_a[4] | 0x80;
    pcVar11 = (char *)0x230;
    uVar7 = 0x1048;
    FUN_1048_0298(0,0x230);
    if (DAT_10f8_4d00 != 0) {
      pcVar11 = (char *)0xc;
      iVar3 = FUN_1058_0314(DAT_10f8_4d00 / 2);
      uVar7 = 0x1080;
      FUN_1080_070a(0,1,0,0,iVar3 + 1,pcVar11);
    }
    local_a[4] = local_a[4] & 0x80;
    if ((char)*(undefined2 *)local_12 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_129 = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
    uVar8 = CONCAT11(uStack_129,uVar2);
    goto LAB_1088_0f49;
  case 0x15:
    local_a[4] = local_a[4] | 0x80;
    iVar5 = FUN_1058_0314(4);
    FUN_1048_0298(0,0x230);
    iVar3 = iVar5 + 4;
    iVar6 = FUN_1058_0314(10);
    FUN_1080_070a(0,1,2,0,iVar6 + 10,iVar3);
    FUN_1060_4d72(0,0,0,iVar5 + 0x191,0x28f,0x33,local_118);
    pcVar11 = local_118;
    uVar7 = 0x1048;
    FUN_1048_00ca(0,pcVar11);
    local_a[4] = local_a[4] & 0x80;
    if ((char)*(undefined2 *)local_12 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_12b = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
    uVar8 = CONCAT11(uStack_12b,uVar2);
LAB_1088_0f49:
    *(undefined2 *)local_12 = uVar8;
LAB_1088_0e48:
    local_12[1] = local_12[1] & 0xfe;
    local_10 = 1;
    break;
  case 0x16:
    local_a[4] = local_a[4] | 0x80;
    pcVar11 = (char *)((undefined2 *)&DAT_10f8_4960)[local_12[2]];
    LOCALUNLOCK(0x1088,pcVar11);
    iVar3 = DAT_10f8_0096 + 1;
    uVar8 = 4;
LAB_1088_1037:
    local_18 = 0;
    uVar7 = 0x1050;
    FUN_1050_0494(0,uVar8,iVar3);
    local_c = 0x233;
    break;
  case 0x17:
    iVar3 = ((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3;
    uVar7 = *(undefined2 *)(iVar3 + 0xa99);
    if ((char)uVar7 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_12d = (undefined1)((uint)uVar7 >> 8);
    *(undefined2 *)(iVar3 + 0xa99) = CONCAT11(uStack_12d,uVar2);
    FUN_1098_12a6(1,0x48,0xf,DAT_10f8_4d1d - 3,DAT_10f8_4d1c - 3);
    iVar3 = ((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3;
    uVar7 = *(undefined2 *)(iVar3 + 0xa9f);
    if ((char)uVar7 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_131 = (undefined1)((uint)uVar7 >> 8);
    *(undefined2 *)(iVar3 + 0xa9f) = CONCAT11(uStack_131,uVar2);
    FUN_1098_12a6(1,0x47,0xf,DAT_10f8_4d1d - 1,DAT_10f8_4d1c - 3);
    iVar3 = ((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3;
    uVar7 = *(undefined2 *)(iVar3 + 0xaa5);
    if ((char)uVar7 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_135 = (undefined1)((uint)uVar7 >> 8);
    *(undefined2 *)(iVar3 + 0xaa5) = CONCAT11(uStack_135,uVar2);
    FUN_1098_12a6(1,0x48,0xf,DAT_10f8_4d1d + 1,DAT_10f8_4d1c - 3);
    iVar3 = ((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3;
    uVar7 = *(undefined2 *)(iVar3 + 0xf1f);
    if ((char)uVar7 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_139 = (undefined1)((uint)uVar7 >> 8);
    *(undefined2 *)(iVar3 + 0xf1f) = CONCAT11(uStack_139,uVar2);
    FUN_1098_12a6(1,0x47,0xf,DAT_10f8_4d1d - 1,DAT_10f8_4d1c + 3);
    iVar3 = ((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3;
    uVar7 = *(undefined2 *)(iVar3 + 0xf25);
    if ((char)uVar7 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_13d = (undefined1)((uint)uVar7 >> 8);
    *(undefined2 *)(iVar3 + 0xf25) = CONCAT11(uStack_13d,uVar2);
    FUN_1098_12a6(1,0x48,0xf,DAT_10f8_4d1d + 1,DAT_10f8_4d1c + 3);
    iVar3 = ((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3;
    uVar7 = *(undefined2 *)(iVar3 + 0xf2b);
    if ((char)uVar7 == '\x1f') {
      uVar2 = 1;
    }
    else {
      uVar2 = 2;
    }
    uStack_141 = (undefined1)((uint)uVar7 >> 8);
    *(undefined2 *)(iVar3 + 0xf2b) = CONCAT11(uStack_141,uVar2);
    pcVar11 = (char *)(DAT_10f8_4d1c + 3);
    uVar7 = 0x1098;
    FUN_1098_12a6(1,0x47,0xf,DAT_10f8_4d1d + 3,pcVar11);
    local_a[4] = local_a[4] & 0x80;
    if ((char)*(undefined2 *)local_12 == '\"') {
      uVar2 = 0x25;
    }
    else {
      uVar2 = 0x40;
    }
    uStack_145 = (undefined1)((uint)*(undefined2 *)local_12 >> 8);
    *(uint *)local_12 = CONCAT11(uStack_145,uVar2);
    local_12[1] = local_12[1] & 0xfe;
    local_10 = 1;
    local_c = 0x3f9;
    break;
  default:
    goto switchD_1088_1713_caseD_b;
  }
  if (local_14 == 0) {
    if (local_c != 0) {
      uVar7 = 0x1048;
      FUN_1048_0298(0,local_c);
    }
  }
  else {
    FUN_1060_4d72(0,0,0,local_14,local_c,0x2e,local_118);
    uVar7 = 0x1048;
    FUN_1048_00ca(0,local_118);
  }
  if (local_16 != 0) {
    uVar7 = 0x1048;
    FUN_1048_0298(0,local_16);
  }
  if (local_e != 0) {
    uVar7 = 0x1090;
    FUN_1090_268a(*(undefined2 *)(local_8 * 2 + 0x444),local_e);
  }
  if (local_10 != 0) {
    iVar3 = FUN_1088_1a2a(local_a);
    if (iVar3 != 0) {
      LOCALUNLOCK(uVar7,((undefined2 *)&DAT_10f8_4960)[local_12[2]]);
      FUN_1088_0196(local_12[2]);
      local_12[2] = 0;
      local_18 = 0;
    }
    uVar7 = 0x10a0;
    FUN_10a0_1326(0,DAT_10f8_4d1d,DAT_10f8_4d1c);
  }
switchD_1088_1713_caseD_b:
  if (local_18 != 0) {
    LOCALUNLOCK(uVar7,((undefined2 *)&DAT_10f8_4960)[local_12[2]],pcVar11);
  }
  return;
}


