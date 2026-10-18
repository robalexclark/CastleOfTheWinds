// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:224c; signature and types are provisional.
// Calls: [FUN_1010_0b0a, FUN_1048_057e, FUN_1058_0314, FUN_1058_14f8, FUN_1090_30a4, FUN_1010_0a70, FUN_1080_03e0, FUN_1010_0b5c, FUN_1080_118e, FUN_1090_2710, FUN_1090_268a, FUN_1010_0b7a, FUN_1090_2764]
// Callers: [FUN_1090_1e62, FUN_1090_2044]

int __stdcall16far FUN_1090_224c(undefined2 *param_1,byte *param_2,int param_3)

{
  byte bVar1;
  int iVar2;
  undefined2 uVar3;
  uint uVar4;
  int in_BX;
  int unaff_BP;
  uint uVar5;
  undefined4 uVar6;
  undefined2 uVar7;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  *param_1 = 0;
  iVar2 = FUN_1090_2710(param_2[1] >> 1);
  if (iVar2 != 0) {
    *param_1 = 0x159;
    return iVar2;
  }
  if (((*param_2 & 1) == 0) && (iVar2 = FUN_1090_2764(param_2[1] >> 1), iVar2 != 0)) {
    bVar1 = param_2[3];
    uVar4 = (uint)(*param_2 >> 1);
    local_8._0_2_ = 0;
    local_8._2_2_ = uVar4;
    if ((*param_2 & 0xfe) != 0) {
      uVar5 = 0;
      do {
        iVar2 = FUN_1058_0314(bVar1 >> 4);
        uVar4 = uVar4 + iVar2;
        uVar5 = uVar5 + 1;
      } while (uVar5 < *param_2 >> 1);
    }
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = ((undefined2 *)&DAT_10f8_4918)[iVar2], iVar2 != 0)) {
      if (iVar2 < 1) {
        *param_1 = 0x316;
        uVar4 = uVar4 << (-(byte)iVar2 & 0x1f);
      }
      else {
        *param_1 = 0x159;
        uVar4 = (int)uVar4 >> ((byte)iVar2 & 0x1f);
      }
    }
LAB_1090_231e:
    uVar3 = FUN_1090_30a4(1,*(undefined1 *)(param_3 + 1));
    iVar2 = FUN_1090_268a(uVar3,uVar4);
    return iVar2;
  }
  switch((param_2[1] >> 1) - 5) {
  case 0:
  case 1:
  case 2:
    uVar3 = 0x504;
    uVar4 = (uint)(param_2[3] >> 4);
    iVar2 = (param_2[1] >> 1) - 4;
    goto LAB_1090_23ac;
  case 3:
    uVar7 = 0;
    uVar3 = 100;
    uVar6 = FUN_1010_0b0a(param_2[3] >> 4,0,DAT_10f8_4d0a,DAT_10f8_4d0c);
    local_8 = FUN_1010_0a70(uVar6,uVar3,uVar7);
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = ((undefined2 *)&DAT_10f8_4918)[iVar2], iVar2 != 0)) {
      if (iVar2 < 1) {
        *param_1 = 0x316;
        FUN_1010_0b5c(&local_8,CONCAT11((char)((uint)iVar2 >> 8),-(char)iVar2));
      }
      else {
        *param_1 = 0x159;
        FUN_1010_0b7a(&local_8,iVar2);
      }
    }
    in_BX = FUN_1058_14f8(local_8);
    break;
  case 4:
    uVar4 = (uint)(*param_2 >> 1);
    uVar5 = 0;
    local_8._2_2_ = uVar4;
    if ((*param_2 & 0xfe) != 0) {
      do {
        iVar2 = FUN_1058_0314(3);
        uVar4 = uVar4 + iVar2;
        uVar5 = uVar5 + 1;
      } while (uVar5 < *param_2 >> 1);
    }
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = ((undefined2 *)&DAT_10f8_4918)[iVar2], iVar2 != 0)) {
      if (iVar2 < 1) {
        *param_1 = 0x316;
        uVar4 = uVar4 << (-(byte)iVar2 & 0x1f);
      }
      else {
        *param_1 = 0x159;
        uVar4 = (int)uVar4 >> ((byte)iVar2 & 0x1f);
      }
    }
    iVar2 = (*(uint *)(param_2 + 2) >> 0xc) + 4;
    uVar5 = *(uint *)(param_2 + 2) & 0xf;
    goto LAB_1090_2674;
  case 9:
    bVar1 = param_2[3];
    uVar4 = (uint)(*param_2 >> 1);
    uVar5 = 0;
    local_8._2_2_ = uVar4;
    if ((*param_2 & 0xfe) != 0) {
      do {
        iVar2 = FUN_1058_0314(bVar1 >> 4);
        uVar4 = uVar4 + iVar2;
        uVar5 = uVar5 + 1;
      } while (uVar5 < *param_2 >> 1);
    }
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = ((undefined2 *)&DAT_10f8_4918)[iVar2], iVar2 != 0)) {
      if (iVar2 < 1) {
        *param_1 = 0x316;
        uVar4 = uVar4 << (-(byte)iVar2 & 0x1f);
      }
      else {
        *param_1 = 0x159;
        uVar4 = (int)uVar4 >> ((byte)iVar2 & 0x1f);
      }
    }
    iVar2 = 0xc;
    uVar5 = 0;
    goto LAB_1090_2674;
  case 0x12:
  case 0x13:
  case 0x15:
    uVar4 = *(uint *)(param_3 + 2);
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = ((undefined2 *)&DAT_10f8_4918)[iVar2], iVar2 != 0)) {
      if (iVar2 < 1) {
        *param_1 = 0x316;
        uVar4 = uVar4 << (-(byte)iVar2 & 0x1f);
      }
      else {
        *param_1 = 0x159;
        uVar4 = (int)uVar4 >> ((byte)iVar2 & 0x1f);
      }
    }
    goto LAB_1090_231e;
  case 0x16:
    uVar3 = 0x506;
    uVar4 = *(uint *)(param_3 + 2);
    iVar2 = 1;
LAB_1090_23ac:
    FUN_1080_03e0(0,0,iVar2,0x20,uVar4,uVar3);
    in_BX = FUN_1048_057e(0);
    break;
  case 0x1c:
    DAT_10f8_032c = 0x39;
    DAT_10f8_032e = 600;
    break;
  case 0x1e:
    bVar1 = param_2[3];
    uVar4 = (uint)(*param_2 >> 1);
    uVar5 = 0;
    local_8._2_2_ = uVar4;
    if ((*param_2 & 0xfe) != 0) {
      do {
        iVar2 = FUN_1058_0314(bVar1 >> 4);
        uVar4 = uVar4 + iVar2;
        uVar5 = uVar5 + 1;
      } while (uVar5 < *param_2 >> 1);
    }
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = ((undefined2 *)&DAT_10f8_4918)[iVar2], iVar2 != 0)) {
      if (iVar2 < 1) {
        *param_1 = 0x316;
        uVar4 = uVar4 << (-(byte)iVar2 & 0x1f);
      }
      else {
        *param_1 = 0x159;
        uVar4 = (int)uVar4 >> ((byte)iVar2 & 0x1f);
      }
    }
    iVar2 = 10;
    uVar5 = param_2[2] & 0xf;
LAB_1090_2674:
    in_BX = FUN_1080_118e(1,uVar5,-uVar4,iVar2);
  }
  return in_BX;
}


