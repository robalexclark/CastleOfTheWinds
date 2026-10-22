// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:070a; signature and types are provisional.
// Calls: [FUN_1078_484a, FUN_1068_1094, FUN_1078_48d0, FUN_1038_07d4, FUN_1048_4fd4, FUN_1090_2096, FUN_1068_1058, FUN_1090_0000, FUN_1000_1e2a, FUN_1040_131e, USER::UPDATEWINDOW, FUN_1000_1e7a, FUN_1030_0546, FUN_1090_2470, FUN_1040_1afe, FUN_1030_00ca, FUN_1090_1036, FUN_1030_0298, FUN_1090_0f68, FUN_1080_1bb8, FUN_1090_3808, FUN_1070_25a6, USER::INVALIDATERECT, FUN_1068_1006, FUN_1020_0ad6, FUN_1090_2e56, FUN_1040_12e0, FUN_1040_12a2, FUN_1040_14f6, FUN_1078_5578, FUN_1068_1372, FUN_1068_0000, FUN_1070_1bbe, FUN_1088_1504, FUN_1090_01e0, FUN_1068_16e0, FUN_1068_04ec, FUN_1040_031a]
// Callers: [FUN_1078_499e, FUN_1070_0c64, FUN_1090_00e4, FUN_1070_21e2, FUN_1068_0332, FUN_1050_1538, FUN_1050_1362, FUN_1068_0618, FUN_1090_01e0, FUN_1090_1112, CHURCHDLGPROC, FUN_1050_1438]

void __stdcall16far
FUN_1068_070a(undefined2 param_1,int param_2,uint param_3,undefined2 param_4,int *param_5,
             int param_6)

{
  int *piVar1;
  uint *puVar2;
  uint uVar3;
  undefined1 *puVar4;
  int iVar5;
  int iVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  int in_DX;
  int *piVar9;
  int unaff_BP;
  char *pcVar10;
  undefined2 uVar11;
  undefined2 *puVar12;
  undefined2 *puVar13;
  undefined1 local_28a [128];
  undefined1 local_20a [128];
  undefined1 local_18a [128];
  undefined1 local_10a [128];
  undefined1 local_8a [128];
  int local_a;
  undefined1 local_8 [2];
  undefined1 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iVar5 = DAT_10d8_0096;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_a = 0;
  uVar7 = 0x1068;
  uVar11 = 0x1068;
  switch(param_6) {
  case 1:
  case 2:
  case 3:
  case 4:
  case 5:
  case 6:
  case 7:
  case 10:
  case 0xb:
  case 0xc:
  case 0x38:
    if (param_2 != 0) {
      param_5 = (int *)-(int)param_5;
    }
    goto LAB_1068_086e;
  case 0xd:
    if (param_2 == 0) {
      DAT_10d8_0090 = param_4;
      DAT_10d8_0092 = param_3;
      DAT_10d8_0094 = param_5;
      uVar7 = uVar11;
    }
    else {
      DAT_10d8_0090 = 2;
      DAT_10d8_0092 = 1;
      DAT_10d8_0094 = (int *)0x0;
      uVar7 = uVar11;
    }
    break;
  case 0xe:
    if (param_2 == 0) {
LAB_1068_08c3:
      FUN_1068_1058(param_3,param_4,param_5);
      uVar7 = uVar11;
      break;
    }
    goto LAB_1068_08b3;
  case 0x19:
    if (param_2 == 0) {
      FUN_1068_1058(0x202,0,0x100);
      FUN_1068_1058(0x303,0,2);
      param_5 = (int *)((char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10d8_0010 + 0x10);
      param_3 = 0x404;
LAB_1068_0909:
      param_4 = 0;
      goto LAB_1068_08c3;
    }
    FUN_1068_1006(0x100);
    FUN_1068_1006(2);
    param_5 = (int *)((char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10d8_0010 + 0x10);
    goto LAB_1068_08b3;
  case 0x1a:
    if (param_2 == 0) {
      param_5 = (int *)0x4;
LAB_1068_091f:
      param_3 = 0x303;
      goto LAB_1068_0909;
    }
    param_5 = (int *)0x4;
    goto LAB_1068_08b3;
  case 0x20:
    uVar7 = 0x1078;
    iVar5 = FUN_1078_48d0(5);
    if (iVar5 == 0) {
      FUN_1078_484a(0x27d,param_5);
      uVar7 = 0x1078;
    }
    break;
  case 0x23:
    uVar7 = 0;
    goto LAB_1068_0b14;
  case 0x24:
    uVar7 = 1;
    goto LAB_1068_0b14;
  case 0x25:
    uVar7 = 2;
    goto LAB_1068_0b14;
  case 0x26:
    uVar7 = 3;
    goto LAB_1068_0b14;
  case 0x27:
    uVar7 = 4;
    goto LAB_1068_0b14;
  case 0x28:
    uVar7 = 5;
    goto LAB_1068_0b14;
  case 0x29:
    uVar7 = 6;
    goto LAB_1068_0b14;
  case 0x2a:
    uVar7 = 7;
    goto LAB_1068_0b14;
  case 0x2b:
    uVar7 = 8;
    goto LAB_1068_0b14;
  case 0x2c:
    uVar7 = 9;
    goto LAB_1068_0b14;
  case 0x2d:
    uVar7 = 10;
    goto LAB_1068_0b14;
  case 0x39:
    if (param_2 == 0) {
      FUN_1030_0298(param_1,0x317);
      iVar5 = *DAT_10d8_4ef0;
      puVar2 = (uint *)(iVar5 + 0xc);
      uVar3 = *puVar2;
      *puVar2 = (uint)((undefined1 *)&DAT_10d8_4e20 + *puVar2);
      piVar1 = (int *)(iVar5 + 0xe);
      *piVar1 = *piVar1 + (uint)(0xb1df < uVar3);
      uVar7 = 0x1030;
    }
    else {
      FUN_1030_0298(param_1,0x318);
      iVar5 = *DAT_10d8_4ef0;
      piVar1 = (int *)(iVar5 + 0xc);
      puVar4 = (undefined1 *)*piVar1;
      *piVar1 = *piVar1 + -20000;
      piVar1 = (int *)(iVar5 + 0xe);
      *piVar1 = *piVar1 - (uint)(puVar4 < (undefined1 *)&DAT_10d8_4e20);
      uVar7 = 0x1030;
    }
    break;
  case 0x3a:
    FUN_1090_2e56(param_5);
    uVar7 = 0x1090;
    break;
  case 0x3c:
  case 0x40:
    if (param_2 != 0) {
      param_5 = (int *)-(int)param_5;
    }
    param_3 = 0;
    goto LAB_1068_086e;
  case 0x3d:
    uVar7 = 0x10;
    goto LAB_1068_0b14;
  case 0x3e:
    uVar7 = 0xb;
    goto LAB_1068_0b14;
  case 0x3f:
    uVar7 = 0x13;
    goto LAB_1068_0b14;
  case 0x46:
    uVar7 = 0xf;
    goto LAB_1068_0b14;
  case 0x47:
    uVar7 = 0x12;
    goto LAB_1068_0b14;
  case 0x48:
    uVar7 = 0x11;
    goto LAB_1068_0b14;
  case 0x49:
    uVar7 = 0x14;
    local_a = 1;
    goto LAB_1068_0b14;
  case 0x5c:
    FUN_1090_0f68();
    uVar7 = 0x1090;
    break;
  case 0x5d:
    if ((param_5 == (int *)((int)(undefined2 *)&DAT_10d8_0000 + 1)) && (param_2 == 0)) {
      uVar7 = 0x1090;
      FUN_1090_2096(0x80,((uint)DAT_10d8_4e22 - DAT_10d8_4cee) * 0x20 + 0x10,
                    ((uint)DAT_10d8_4e23 - DAT_10d8_3d92) * 0x20 + 0x10);
    }
    if (param_2 != 0) {
      param_5 = (int *)-(int)param_5;
    }
    FUN_1068_1372(param_1,param_5,0x15);
    INVALIDATERECT(uVar7,0,0,0,DAT_10d8_4fc6);
    uVar7 = 0x32f0;
    break;
  case 0x5f:
    FUN_1090_1036();
    uVar7 = 0x1090;
    break;
  case 100:
    uVar3 = (uint)(((ulong)DAT_10d8_4e04 * ZEXT24(param_5) & 0xffff) / 100);
    FUN_1090_2470(DAT_10d8_4e23,DAT_10d8_4e22);
    uVar3 = (param_3 - uVar3 & ~-(uint)(param_3 < uVar3)) + uVar3 + DAT_10d8_4e02;
    DAT_10d8_4e02 = (uVar3 - DAT_10d8_4e04 & -(uint)(uVar3 < DAT_10d8_4e04)) + DAT_10d8_4e04;
    FUN_1048_4fd4(0,0,0,0,899,0x69,local_8a);
    FUN_1030_00ca(1,local_8a);
    goto LAB_1068_0afa;
  case 0x65:
    uVar7 = 0xe;
    param_5 = DAT_10d8_4a3a;
    param_2 = 1;
LAB_1068_0b14:
    if (param_2 != 0) {
      param_5 = (int *)-(int)param_5;
    }
    FUN_1068_1372(param_1,param_5,uVar7);
    uVar7 = uVar11;
    break;
  case 0x67:
    uVar3 = FUN_1040_12a2();
    FUN_1040_131e(uVar3 - DAT_10d8_4e0c,(in_DX - DAT_10d8_4e0e) - (uint)(uVar3 < DAT_10d8_4e0c));
    uVar7 = 0x1040;
    break;
  case 0x68:
    FUN_1090_0000(param_5);
    uVar7 = 0x1090;
    break;
  case 0x69:
    FUN_1090_01e0(0,param_5);
    uVar7 = 0x1090;
    break;
  case 0x6a:
    uVar3 = FUN_1040_12e0();
    FUN_1040_14f6((DAT_10d8_4e0c - uVar3) + -1,
                  ((DAT_10d8_4e0e - in_DX) - (uint)(DAT_10d8_4e0c < uVar3)) -
                  (uint)(DAT_10d8_4e0c - uVar3 == 0));
    uVar7 = 0x1040;
    break;
  case 0x6e:
  case 0x6f:
  case 0x70:
  case 0x71:
    if (*(char *)(param_6 + 0x4d88) < '\0') {
      FUN_1068_1094(param_1,4,-(int)*(char *)(param_6 + 0x4d88),param_6 + -0x6a);
    }
    uVar7 = uVar11;
    if (-1 < *(char *)(param_6 + 0x4d8c)) break;
    param_5 = (int *)-(int)*(char *)(param_6 + 0x4d8c);
    param_3 = 2;
    param_6 = param_6 + -0x6a;
LAB_1068_086e:
    FUN_1068_1094(param_1,param_3,param_5,param_6);
    uVar7 = uVar11;
    break;
  case 0x72:
    uVar3 = (DAT_10d8_4e08 * (int)param_5) / 100;
    if (DAT_10d8_4e08 < 0) {
      uVar7 = 0x3d4;
      goto LAB_1068_0bde;
    }
    FUN_1090_2470(DAT_10d8_4e23,DAT_10d8_4e22);
    if ((int)param_3 < (int)uVar3) {
      param_3 = uVar3;
    }
    if ((DAT_10d8_4e06 < 0) &&
       (param_5 == (int *)((char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10d8_0010 + 0x54))) {
      param_3 = DAT_10d8_4e08 - DAT_10d8_4e06;
    }
    DAT_10d8_4e06 = param_3 + DAT_10d8_4e06;
    if (DAT_10d8_4e08 < DAT_10d8_4e06) {
      DAT_10d8_4e06 = DAT_10d8_4e08;
    }
    FUN_1048_4fd4(0,0,0,0,0x3c8,0x69,local_10a);
    FUN_1030_00ca(1,local_10a);
    uVar7 = 1;
    goto LAB_1068_0afc;
  case 0x73:
    iVar5 = 0;
    pcVar10 = (char *)&DAT_10d8_4dfa;
    local_6 = (undefined1 *)&DAT_10d8_4dfe;
    do {
      if (*pcVar10 < '\0') {
        FUN_1068_1094(param_1,2,-(int)*pcVar10,iVar5 + 4);
      }
      iVar5 = iVar5 + 1;
      pcVar10 = pcVar10 + 1;
      uVar7 = uVar11;
    } while (pcVar10 < (char *)&DAT_10d8_4dfe);
    break;
  case 0x78:
    FUN_1090_2470(DAT_10d8_4e23,DAT_10d8_4e22);
    do {
      iVar5 = FUN_1068_04ec(local_8,0x20,0x40c);
    } while (iVar5 != 0);
    do {
      iVar5 = FUN_1068_04ec(local_8,0x20,0x40e);
    } while (iVar5 != 0);
    FUN_1030_0298(1,900);
LAB_1068_0afa:
    uVar7 = 0;
LAB_1068_0afc:
    FUN_1030_0546(uVar7);
    uVar7 = 0x1030;
    break;
  case 0x7c:
    goto LAB_1068_0cd6;
  case 0x7d:
    param_5 = (int *)0x9;
    param_3 = 0xffff;
LAB_1068_0cd6:
    FUN_1080_1bb8(param_3,param_5);
    uVar7 = 0x1080;
    break;
  case 0x7e:
    iVar5 = FUN_1040_1afe(0,8,9);
    if (iVar5 == 0) {
      puVar13 = (undefined2 *)&DAT_10d8_4f1e;
      puVar12 = (undefined2 *)&DAT_10d8_4dec;
      iVar5 = FUN_1040_031a(2);
      FUN_1068_0000(0,0,0,0x7f,iVar5 + 1,puVar12,puVar13);
      FUN_1030_0298(1,0x2b3);
      DAT_10d8_0410 = 1;
      uVar7 = 0x1030;
      break;
    }
    uVar7 = 0x402;
LAB_1068_0bde:
    FUN_1030_0298(1,uVar7);
    uVar7 = 0x1030;
    break;
  case 0x7f:
    iVar6 = FUN_1040_1afe(0,8,9);
    if (iVar6 == 0) {
      if (DAT_10d8_0096 < 3) {
        iVar6 = 3;
        piVar9 = (int *)&DAT_10d8_3e08;
        do {
          if ((*piVar9 != 0) || (piVar9[1] != 0)) {
            iVar5 = iVar6;
          }
          iVar6 = iVar6 + 1;
          piVar9 = piVar9 + 0x12;
        } while (piVar9 < (int *)0x418c);
      }
      else {
        iVar5 = 2;
      }
      FUN_1090_3808(0);
      FUN_1030_0298(1,0x2b4);
      if (DAT_10d8_4fce == '\x02') {
        FUN_1000_1e7a(1);
      }
      if (DAT_10d8_0096 != iVar5) {
        FUN_1038_07d4(0,0,iVar5);
      }
      DAT_10d8_0410 = 0;
      uVar7 = 0x1000;
      FUN_1000_1e2a();
      DAT_10d8_023e = 0;
      if (DAT_10d8_0098 == 1) {
        uVar7 = 0x1020;
        FUN_1020_0ad6();
      }
      if (DAT_10d8_00b6 != 0) {
        DAT_10d8_4e20 = DAT_10d8_4e20 | 1;
      }
      UPDATEWINDOW(uVar7,DAT_10d8_4fc6);
      if (DAT_10d8_00b6 != 0) {
        DAT_10d8_4e20 = DAT_10d8_4e20 & 0xfe;
      }
      FUN_1090_3808(1);
      uVar7 = 0x1090;
    }
    else {
      FUN_1030_0298(1,0x402);
      DAT_10d8_0410 = 0;
      uVar7 = 0x1030;
    }
    break;
  case 0x82:
    if (param_2 == 0) {
      param_5 = (int *)0x1000;
      goto LAB_1068_091f;
    }
    param_5 = (int *)0x1000;
    goto LAB_1068_08b3;
  case 0x83:
    if (param_2 == 0) {
      param_5 = (int *)0x800;
      goto LAB_1068_091f;
    }
    param_5 = (int *)0x800;
    goto LAB_1068_08b3;
  case 0x84:
    if (param_2 == 0) {
      param_5 = (int *)((char *)s_Undistributed_points_available__e_10d8_01ea + 0x16);
      goto LAB_1068_091f;
    }
    param_5 = (int *)((char *)s_Undistributed_points_available__e_10d8_01ea + 0x16);
    goto LAB_1068_08b3;
  case 0x85:
    if (param_2 == 0) {
      param_5 = (int *)((int)(undefined2 *)&DAT_10d8_0000 + 1);
      goto LAB_1068_091f;
    }
    param_5 = (int *)((int)(undefined2 *)&DAT_10d8_0000 + 1);
    goto LAB_1068_08b3;
  case 0x86:
    if (param_2 == 0) {
      param_5 = (int *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10d8_0010;
      goto LAB_1068_091f;
    }
    param_5 = (int *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10d8_0010;
LAB_1068_08b3:
    FUN_1068_1006(param_5);
    uVar7 = uVar11;
    break;
  case 0x8c:
    iVar5 = FUN_1068_16e0(param_5);
    uVar7 = uVar11;
    if (iVar5 == 0) break;
    iVar5 = *param_5;
    *(byte *)(iVar5 + 0xb) = *(byte *)(iVar5 + 0xb) & 0xfd;
    iVar6 = FUN_1088_1504(DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(iVar5 + 0x17),
                          *(undefined1 *)(iVar5 + 0x16));
    uVar7 = 0x1088;
    if (iVar6 == 0) break;
    puVar4 = local_18a;
    uVar11 = 0x71;
    uVar7 = FUN_1078_5578(0,*(undefined1 *)(iVar5 + 1));
    FUN_1048_4fd4(0,0,0,0x387,uVar7,uVar11,puVar4);
    puVar4 = local_18a;
    goto LAB_1068_0ec5;
  case 0x8d:
    iVar5 = FUN_1068_16e0(param_5);
    uVar7 = uVar11;
    if (iVar5 == 0) break;
    iVar5 = *param_5;
    *(char *)(iVar5 + 7) = *(char *)(iVar5 + 7) + (char)param_3;
    iVar6 = FUN_1088_1504(DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(iVar5 + 0x17),
                          *(undefined1 *)(iVar5 + 0x16));
    uVar7 = 0x1088;
    if (iVar6 == 0) break;
    puVar4 = local_20a;
    uVar11 = 0x71;
    uVar7 = FUN_1078_5578(0,*(undefined1 *)(iVar5 + 1));
    if ((int)param_3 < 1) {
      uVar8 = 0x389;
    }
    else {
      uVar8 = 0x388;
    }
    FUN_1048_4fd4(0,0,0,uVar8,uVar7,uVar11,puVar4);
    puVar4 = local_20a;
    goto LAB_1068_0ec5;
  case 0x8e:
    iVar5 = FUN_1068_16e0(param_5);
    if (iVar5 == 0) break;
    iVar5 = *param_5;
    *(char *)(iVar5 + 6) = *(char *)(iVar5 + 6) + (char)param_3;
    iVar6 = FUN_1088_1504(DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(iVar5 + 0x17),
                          *(undefined1 *)(iVar5 + 0x16));
    uVar7 = 0x1088;
    if (iVar6 == 0) break;
    puVar4 = local_28a;
    uVar11 = 0x71;
    uVar7 = FUN_1078_5578(0,*(undefined1 *)(iVar5 + 1));
    if ((int)param_3 < 0) {
      uVar8 = 0x388;
    }
    else {
      uVar8 = 0x389;
    }
    FUN_1048_4fd4(0,0,0,uVar8,uVar7,uVar11,puVar4);
    puVar4 = local_28a;
LAB_1068_0ec5:
    FUN_1030_00ca(0,puVar4);
    uVar7 = 0x1030;
    break;
  case 0x8f:
    FUN_1030_0298(1,0x33c);
    DAT_10d8_023a = 0x39;
    DAT_10d8_023c = param_5;
    uVar7 = 0x1030;
    break;
  case 0x90:
    FUN_1070_25a6(param_3,param_4,param_5);
    uVar7 = 0x1070;
    break;
  case 0x91:
    FUN_1070_1bbe(param_3,param_5,DAT_10d8_4fc6);
    uVar7 = 0x1070;
  }
  if (local_a != 0) {
    INVALIDATERECT(uVar7,0,0,0,DAT_10d8_4fc6);
  }
  return;
}


