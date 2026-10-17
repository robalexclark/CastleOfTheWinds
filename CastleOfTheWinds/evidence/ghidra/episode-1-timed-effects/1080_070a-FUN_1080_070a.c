// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:070a; signature and types are provisional.
// Calls: [FUN_1090_268a, FUN_1080_04ec, FUN_1090_30a4, FUN_1090_2710, FUN_1098_1158, FUN_1080_17da, FUN_1088_1aee, FUN_1058_12a4, FUN_10a8_0000, FUN_1048_0298, FUN_10a8_0f68, FUN_10a8_01e0, FUN_1080_0000, FUN_1058_12e2, FUN_10a8_2470, FUN_1048_057e, FUN_1080_146c, FUN_1000_1e46, FUN_1058_1b00, FUN_1050_0494, FUN_1088_24f8, FUN_10a0_14ce, USER::UPDATEWINDOW, FUN_1038_0ad6, FUN_1000_1e96, FUN_1080_118e, FUN_1058_14f8, FUN_10a8_2e56, FUN_1060_4d72, FUN_1048_00ca, FUN_10a8_3854, FUN_1058_0314, FUN_1058_1320, FUN_1080_1100, FUN_1080_1152, FUN_10a8_2096, USER::INVALIDATERECT, FUN_10a8_1036]
// Callers: [FUN_1068_134c, FUN_1068_1422, CHURCHDLGPROC, FUN_10a8_01e0, FUN_1090_27de, FUN_1080_0332, FUN_1068_1522, FUN_1088_2134, FUN_10a8_1112, FUN_1088_0b70, FUN_1080_0618, FUN_10a8_00e4]

void __stdcall16far
FUN_1080_070a(undefined2 param_1,int param_2,uint param_3,undefined2 param_4,int *param_5,
             int param_6)

{
  int *piVar1;
  uint *puVar2;
  uint uVar3;
  undefined1 *puVar4;
  int iVar5;
  int iVar6;
  undefined2 uVar7;
  int in_DX;
  int *piVar8;
  int unaff_BP;
  char *pcVar9;
  undefined2 uVar10;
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
  
  iVar5 = DAT_10f8_0096;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_a = 0;
  uVar11 = 0x1080;
  uVar10 = 0x1080;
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
    goto LAB_1080_0898;
  case 0xd:
    if (param_2 == 0) {
      DAT_10f8_0090 = param_4;
      DAT_10f8_0092 = param_3;
      DAT_10f8_0094 = param_5;
      uVar11 = uVar10;
    }
    else {
      DAT_10f8_0090 = 2;
      DAT_10f8_0092 = 1;
      DAT_10f8_0094 = (int *)0x0;
      uVar11 = uVar10;
    }
    break;
  case 0xe:
    if (param_2 == 0) {
LAB_1080_08ed:
      FUN_1080_1152(param_3,param_4,param_5);
      uVar11 = uVar10;
      break;
    }
    goto LAB_1080_08dd;
  case 0x19:
    if (param_2 == 0) {
      FUN_1080_1152(0x202,0,0x100);
      FUN_1080_1152(0x303,0,2);
      param_5 = (int *)((char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x10);
      param_3 = 0x404;
LAB_1080_0933:
      param_4 = 0;
      goto LAB_1080_08ed;
    }
    FUN_1080_1100(0x100);
    FUN_1080_1100(2);
    param_5 = (int *)((char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x10);
    goto LAB_1080_08dd;
  case 0x1a:
    if (param_2 == 0) {
      param_5 = (int *)0x4;
LAB_1080_0949:
      param_3 = 0x303;
      goto LAB_1080_0933;
    }
    param_5 = (int *)0x4;
    goto LAB_1080_08dd;
  case 0x20:
    uVar11 = 0x1090;
    iVar5 = FUN_1090_2710(5);
    if (iVar5 == 0) {
      FUN_1090_268a(0x27d,param_5);
      uVar11 = 0x1090;
    }
    break;
  case 0x23:
    uVar11 = 0;
    goto LAB_1080_0b3e;
  case 0x24:
    uVar11 = 1;
    goto LAB_1080_0b3e;
  case 0x25:
    uVar11 = 2;
    goto LAB_1080_0b3e;
  case 0x26:
    uVar11 = 3;
    goto LAB_1080_0b3e;
  case 0x27:
    uVar11 = 4;
    goto LAB_1080_0b3e;
  case 0x28:
    uVar11 = 5;
    goto LAB_1080_0b3e;
  case 0x29:
    uVar11 = 6;
    goto LAB_1080_0b3e;
  case 0x2a:
    uVar11 = 7;
    goto LAB_1080_0b3e;
  case 0x2b:
    uVar11 = 8;
    goto LAB_1080_0b3e;
  case 0x2c:
    uVar11 = 9;
    goto LAB_1080_0b3e;
  case 0x2d:
    uVar11 = 10;
    goto LAB_1080_0b3e;
  case 0x39:
    if (param_2 == 0) {
      FUN_1048_0298(param_1,0x317);
      iVar5 = *DAT_10f8_4dea;
      puVar2 = (uint *)(iVar5 + 0xc);
      uVar3 = *puVar2;
      *puVar2 = (int)(undefined2 *)&DAT_10f8_4e20 + *puVar2;
      piVar1 = (int *)(iVar5 + 0xe);
      *piVar1 = *piVar1 + (uint)(0xb1df < uVar3);
      uVar11 = 0x1048;
    }
    else {
      FUN_1048_0298(param_1,0x318);
      iVar5 = *DAT_10f8_4dea;
      piVar1 = (int *)(iVar5 + 0xc);
      puVar12 = (undefined2 *)*piVar1;
      *piVar1 = *piVar1 + -20000;
      piVar1 = (int *)(iVar5 + 0xe);
      *piVar1 = *piVar1 - (uint)(puVar12 < (undefined2 *)&DAT_10f8_4e20);
      uVar11 = 0x1048;
    }
    break;
  case 0x3a:
    FUN_10a8_2e56(param_5);
    uVar11 = 0x10a8;
    break;
  case 0x3c:
  case 0x40:
    if (param_2 != 0) {
      param_5 = (int *)-(int)param_5;
    }
    param_3 = 0;
    goto LAB_1080_0898;
  case 0x3d:
    uVar11 = 0x10;
    goto LAB_1080_0b3e;
  case 0x3e:
    uVar11 = 0xb;
    goto LAB_1080_0b3e;
  case 0x3f:
    uVar11 = 0x13;
    goto LAB_1080_0b3e;
  case 0x46:
    uVar11 = 0xf;
    goto LAB_1080_0b3e;
  case 0x47:
    uVar11 = 0x12;
    goto LAB_1080_0b3e;
  case 0x48:
    uVar11 = 0x11;
    goto LAB_1080_0b3e;
  case 0x49:
    uVar11 = 0x14;
    local_a = 1;
    goto LAB_1080_0b3e;
  case 0x5c:
    FUN_10a8_0f68();
    uVar11 = 0x10a8;
    break;
  case 0x5d:
    if ((param_5 == (int *)((int)(undefined2 *)&DAT_10f8_0000 + 1)) && (param_2 == 0)) {
      uVar11 = 0x10a8;
      FUN_10a8_2096(0x80,((uint)DAT_10f8_4d1c - DAT_10f8_4be8) * 0x20 + 0x10,
                    ((uint)DAT_10f8_4d1d - DAT_10f8_3d84) * 0x20 + 0x10);
    }
    if (param_2 != 0) {
      param_5 = (int *)-(int)param_5;
    }
    FUN_1080_146c(param_1,param_5,0x15);
    INVALIDATERECT(uVar11,0,0,0,DAT_10f8_4eae);
    uVar11 = 0x2cf0;
    break;
  case 0x5f:
    FUN_10a8_1036();
    uVar11 = 0x10a8;
    break;
  case 100:
    uVar3 = (uint)(((ulong)DAT_10f8_4cfe * ZEXT24(param_5) & 0xffff) / 100);
    FUN_10a8_2470(DAT_10f8_4d1d,DAT_10f8_4d1c);
    uVar3 = (param_3 - uVar3 & ~-(uint)(param_3 < uVar3)) + uVar3 + DAT_10f8_4cfc;
    DAT_10f8_4cfc = (uVar3 - DAT_10f8_4cfe & -(uint)(uVar3 < DAT_10f8_4cfe)) + DAT_10f8_4cfe;
    FUN_1060_4d72(0,0,0,0,899,0x69,local_8a);
    FUN_1048_00ca(1,local_8a);
    goto LAB_1080_0b24;
  case 0x65:
    uVar11 = 0xe;
    param_5 = DAT_10f8_4934;
    param_2 = 1;
LAB_1080_0b3e:
    if (param_2 != 0) {
      param_5 = (int *)-(int)param_5;
    }
    FUN_1080_146c(param_1,param_5,uVar11);
    uVar11 = uVar10;
    break;
  case 0x67:
    uVar3 = FUN_1058_12a4();
    FUN_1058_1320(uVar3 - DAT_10f8_4d06,(in_DX - DAT_10f8_4d08) - (uint)(uVar3 < DAT_10f8_4d06));
    uVar11 = 0x1058;
    break;
  case 0x68:
    FUN_10a8_0000(param_5);
    uVar11 = 0x10a8;
    break;
  case 0x69:
    FUN_10a8_01e0(0,param_5);
    uVar11 = 0x10a8;
    break;
  case 0x6a:
    uVar3 = FUN_1058_12e2();
    FUN_1058_14f8((DAT_10f8_4d06 - uVar3) + -1,
                  ((DAT_10f8_4d08 - in_DX) - (uint)(DAT_10f8_4d06 < uVar3)) -
                  (uint)(DAT_10f8_4d06 - uVar3 == 0));
    uVar11 = 0x1058;
    break;
  case 0x6e:
  case 0x6f:
  case 0x70:
  case 0x71:
    if (*(char *)(param_6 + 0x4c82) < '\0') {
      FUN_1080_118e(param_1,4,-(int)*(char *)(param_6 + 0x4c82),param_6 + -0x6a);
    }
    uVar11 = uVar10;
    if (-1 < *(char *)(param_6 + 0x4c86)) break;
    param_5 = (int *)-(int)*(char *)(param_6 + 0x4c86);
    param_3 = 2;
    param_6 = param_6 + -0x6a;
LAB_1080_0898:
    FUN_1080_118e(param_1,param_3,param_5,param_6);
    uVar11 = uVar10;
    break;
  case 0x72:
    uVar3 = (DAT_10f8_4d02 * (int)param_5) / 100;
    if (DAT_10f8_4d02 < 0) {
      uVar11 = 0x3d4;
      goto LAB_1080_0c08;
    }
    FUN_10a8_2470(DAT_10f8_4d1d,DAT_10f8_4d1c);
    if ((int)param_3 < (int)uVar3) {
      param_3 = uVar3;
    }
    if ((DAT_10f8_4d00 < 0) &&
       (param_5 == (int *)((char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x54))) {
      param_3 = DAT_10f8_4d02 - DAT_10f8_4d00;
    }
    DAT_10f8_4d00 = param_3 + DAT_10f8_4d00;
    if (DAT_10f8_4d02 < DAT_10f8_4d00) {
      DAT_10f8_4d00 = DAT_10f8_4d02;
    }
    FUN_1060_4d72(0,0,0,0,0x3c8,0x69,local_10a);
    FUN_1048_00ca(1,local_10a);
    uVar11 = 1;
    goto LAB_1080_0b26;
  case 0x73:
    iVar5 = 0;
    pcVar9 = (char *)&DAT_10f8_4cf4;
    local_6 = (undefined1 *)&DAT_10f8_4cf8;
    do {
      if (*pcVar9 < '\0') {
        FUN_1080_118e(param_1,2,-(int)*pcVar9,iVar5 + 4);
      }
      iVar5 = iVar5 + 1;
      pcVar9 = pcVar9 + 1;
      uVar11 = uVar10;
    } while (pcVar9 < (char *)&DAT_10f8_4cf8);
    break;
  case 0x78:
    FUN_10a8_2470(DAT_10f8_4d1d,DAT_10f8_4d1c);
    do {
      iVar5 = FUN_1080_04ec(local_8,0x20,0x504);
    } while (iVar5 != 0);
    do {
      iVar5 = FUN_1080_04ec(local_8,0x20,0x506);
    } while (iVar5 != 0);
    FUN_1048_0298(1,900);
LAB_1080_0b24:
    uVar11 = 0;
LAB_1080_0b26:
    FUN_1048_057e(uVar11);
    uVar11 = 0x1048;
    break;
  case 0x7c:
    goto LAB_1080_0d00;
  case 0x7d:
    param_5 = (int *)0x9;
    param_3 = 0xffff;
LAB_1080_0d00:
    FUN_1098_1158(param_3,param_5);
    uVar11 = 0x1098;
    break;
  case 0x7e:
    iVar5 = FUN_1058_1b00(0,8,9);
    if (iVar5 == 0) {
      puVar13 = (undefined2 *)&DAT_10f8_4e1e;
      puVar12 = (undefined2 *)&DAT_10f8_4ce6;
      iVar5 = FUN_1058_0314(2);
      FUN_1080_0000(0,0,0,0x7f,iVar5 + 1,puVar12,puVar13);
      FUN_1048_0298(1,0x2b3);
      DAT_10f8_0508 = 1;
      uVar11 = 0x1048;
      break;
    }
    uVar11 = 0x402;
LAB_1080_0c08:
    FUN_1048_0298(1,uVar11);
    uVar11 = 0x1048;
    break;
  case 0x7f:
    iVar6 = FUN_1058_1b00(0,8,9);
    if (iVar6 == 0) {
      if (DAT_10f8_0096 < 3) {
        iVar6 = 3;
        piVar8 = (int *)&DAT_10f8_3df8;
        do {
          if ((*piVar8 != 0) || (piVar8[1] != 0)) {
            iVar5 = iVar6;
          }
          iVar6 = iVar6 + 1;
          piVar8 = piVar8 + 0x12;
        } while (piVar8 < (int *)0x3e65);
      }
      else if (DAT_10f8_0096 < 7) {
        iVar5 = 2;
      }
      else if (DAT_10f8_0096 < 10) {
        iVar6 = 10;
        piVar8 = (int *)&DAT_10f8_3ef4;
        do {
          if ((*piVar8 != 0) || (piVar8[1] != 0)) {
            iVar5 = iVar6;
          }
          iVar6 = iVar6 + 1;
          piVar8 = piVar8 + 0x12;
        } while (piVar8 < (int *)0x405d);
      }
      else if (DAT_10f8_0096 < 0x15) {
        iVar5 = 9;
      }
      FUN_10a8_3854(0);
      FUN_1048_0298(1,0x2b4);
      if (DAT_10f8_4eb6 == '\x02') {
        FUN_1000_1e96(1);
      }
      if (DAT_10f8_0096 != iVar5) {
        FUN_1050_0494(0,0,iVar5);
      }
      DAT_10f8_0508 = 0;
      uVar11 = 0x1000;
      FUN_1000_1e46();
      DAT_10f8_0330 = 0;
      if (DAT_10f8_0098 == 1) {
        uVar11 = 0x1038;
        FUN_1038_0ad6();
      }
      if (DAT_10f8_00b6 != 0) {
        DAT_10f8_4d1a = DAT_10f8_4d1a | 1;
      }
      UPDATEWINDOW(uVar11,DAT_10f8_4eae);
      if (DAT_10f8_00b6 != 0) {
        DAT_10f8_4d1a = DAT_10f8_4d1a & 0xfe;
      }
      FUN_10a8_3854(1);
      uVar11 = 0x10a8;
    }
    else {
      FUN_1048_0298(1,0x402);
      DAT_10f8_0508 = 0;
      uVar11 = 0x1048;
    }
    break;
  case 0x82:
    if (param_2 == 0) {
      param_5 = (int *)0x1000;
      goto LAB_1080_0949;
    }
    param_5 = (int *)0x1000;
    goto LAB_1080_08dd;
  case 0x83:
    if (param_2 == 0) {
      param_5 = (int *)0x800;
      goto LAB_1080_0949;
    }
    param_5 = (int *)0x800;
    goto LAB_1080_08dd;
  case 0x84:
    if (param_2 == 0) {
      param_5 = (int *)0x200;
      goto LAB_1080_0949;
    }
    param_5 = (int *)0x200;
    goto LAB_1080_08dd;
  case 0x85:
    if (param_2 == 0) {
      param_5 = (int *)((int)(undefined2 *)&DAT_10f8_0000 + 1);
      goto LAB_1080_0949;
    }
    param_5 = (int *)((int)(undefined2 *)&DAT_10f8_0000 + 1);
    goto LAB_1080_08dd;
  case 0x86:
    if (param_2 == 0) {
      param_5 = (int *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010;
      goto LAB_1080_0949;
    }
    param_5 = (int *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010;
LAB_1080_08dd:
    FUN_1080_1100(param_5);
    uVar11 = uVar10;
    break;
  case 0x8c:
    iVar5 = FUN_1080_17da(param_5);
    uVar11 = uVar10;
    if (iVar5 == 0) break;
    iVar5 = *param_5;
    *(byte *)(iVar5 + 0xb) = *(byte *)(iVar5 + 0xb) & 0xfd;
    iVar6 = FUN_10a0_14ce(DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(iVar5 + 0x17),
                          *(undefined1 *)(iVar5 + 0x16));
    uVar11 = 0x10a0;
    if (iVar6 == 0) break;
    puVar4 = local_18a;
    uVar10 = 0x71;
    uVar11 = FUN_1090_30a4(0,*(undefined1 *)(iVar5 + 1));
    FUN_1060_4d72(0,0,0,0x387,uVar11,uVar10,puVar4);
    puVar4 = local_18a;
    goto LAB_1080_0f29;
  case 0x8d:
    iVar5 = FUN_1080_17da(param_5);
    uVar11 = uVar10;
    if (iVar5 == 0) break;
    iVar5 = *param_5;
    *(char *)(iVar5 + 7) = *(char *)(iVar5 + 7) + (char)param_3;
    iVar6 = FUN_10a0_14ce(DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(iVar5 + 0x17),
                          *(undefined1 *)(iVar5 + 0x16));
    uVar11 = 0x10a0;
    if (iVar6 == 0) break;
    puVar4 = local_20a;
    uVar10 = 0x71;
    uVar11 = FUN_1090_30a4(0,*(undefined1 *)(iVar5 + 1));
    if ((int)param_3 < 1) {
      uVar7 = 0x389;
    }
    else {
      uVar7 = 0x388;
    }
    FUN_1060_4d72(0,0,0,uVar7,uVar11,uVar10,puVar4);
    puVar4 = local_20a;
    goto LAB_1080_0f29;
  case 0x8e:
    iVar5 = FUN_1080_17da(param_5);
    if (iVar5 == 0) break;
    iVar5 = *param_5;
    *(char *)(iVar5 + 6) = *(char *)(iVar5 + 6) + (char)param_3;
    iVar6 = FUN_10a0_14ce(DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(iVar5 + 0x17),
                          *(undefined1 *)(iVar5 + 0x16));
    uVar11 = 0x10a0;
    if (iVar6 == 0) break;
    puVar4 = local_28a;
    uVar10 = 0x71;
    uVar11 = FUN_1090_30a4(0,*(undefined1 *)(iVar5 + 1));
    if ((int)param_3 < 0) {
      uVar7 = 0x388;
    }
    else {
      uVar7 = 0x389;
    }
    FUN_1060_4d72(0,0,0,uVar7,uVar11,uVar10,puVar4);
    puVar4 = local_28a;
LAB_1080_0f29:
    FUN_1048_00ca(0,puVar4);
    uVar11 = 0x1048;
    break;
  case 0x8f:
    FUN_1048_0298(1,0x33c);
    DAT_10f8_032c = 0x39;
    DAT_10f8_032e = param_5;
    uVar11 = 0x1048;
    break;
  case 0x90:
    FUN_1088_24f8(param_3,param_4,param_5);
    uVar11 = 0x1088;
    break;
  case 0x91:
    if (param_5 == (int *)0xa) {
      param_5 = (int *)0xf;
    }
    if ((DAT_10f8_4eb6 != '\x01') && (param_5 == (int *)0xf)) {
      FUN_1000_1e96(1);
    }
    uVar11 = 0x1088;
    FUN_1088_1aee(param_3,param_5,DAT_10f8_4eae);
    if (param_5 == (int *)0x2) {
      DAT_10f8_4eb7 = DAT_10f8_4eb7 | 8;
    }
    else if (param_5 == (int *)0xf) {
      *(byte *)(*DAT_10f8_4c28 + 8) = *(byte *)(*DAT_10f8_4c28 + 8) & 0xfb;
      iVar5 = *DAT_10f8_4c28;
      *(uint *)(iVar5 + 0xc) = *(uint *)(iVar5 + 0xc) & 0xfc00;
      *(undefined2 *)(iVar5 + 0x10) = 0;
      *(undefined2 *)(iVar5 + 0x14) = 0;
      *(undefined2 *)(iVar5 + 0x12) = 0;
    }
    break;
  case 0xa6:
    FUN_1088_1aee(3,0xc,DAT_10f8_4eae);
    iVar5 = *DAT_10f8_4c28;
    *(undefined2 *)(iVar5 + 0xc) =
         CONCAT11((byte)((uint)*(undefined2 *)(iVar5 + 0xc) >> 8) & 0xfc,0x91);
    *(undefined2 *)(iVar5 + 0x10) = 0xf;
    *(undefined2 *)(iVar5 + 0x12) = 1;
    *(undefined2 *)(iVar5 + 0x14) = 0;
    uVar11 = 0x1088;
  }
  if (local_a != 0) {
    INVALIDATERECT(uVar11,0,0,0,DAT_10f8_4eae);
  }
  return;
}


