// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:440c; signature and types are provisional.
// Calls: [FUN_1068_1094, FUN_1068_03e0, FUN_1030_0546, FUN_1078_4924, FUN_1040_14f6, FUN_1040_031a, FUN_1010_0a70, FUN_1078_484a, FUN_1010_0b7a, FUN_1010_0b5c, FUN_1078_48d0, FUN_1078_5578, FUN_1010_0b0a]
// Callers: [FUN_1078_4204, FUN_1078_4022, FUN_1078_15b0]

int __stdcall16far FUN_1078_440c(undefined2 *param_1,byte *param_2,int param_3)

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
  uStack_4 = 0x10d8;
  *param_1 = 0;
  iVar2 = FUN_1078_48d0(param_2[1] >> 1);
  if (iVar2 != 0) {
    *param_1 = 0x159;
    return iVar2;
  }
  if (((*param_2 & 1) == 0) && (iVar2 = FUN_1078_4924(param_2[1] >> 1), iVar2 != 0)) {
    bVar1 = param_2[3];
    uVar4 = (uint)(*param_2 >> 1);
    local_8._0_2_ = 0;
    local_8._2_2_ = uVar4;
    if ((*param_2 & 0xfe) != 0) {
      uVar5 = 0;
      do {
        iVar2 = FUN_1040_031a(bVar1 >> 4);
        uVar4 = uVar4 + iVar2;
        uVar5 = uVar5 + 1;
      } while (uVar5 < *param_2 >> 1);
    }
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = *(int *)((undefined1 *)&DAT_10d8_4a1e + iVar2 * 2), iVar2 != 0)) {
      if (iVar2 < 1) {
        *param_1 = 0x316;
        uVar4 = uVar4 << (-(byte)iVar2 & 0x1f);
      }
      else {
        *param_1 = 0x159;
        uVar4 = (int)uVar4 >> ((byte)iVar2 & 0x1f);
      }
    }
LAB_1078_44de:
    uVar3 = FUN_1078_5578(1,*(undefined1 *)(param_3 + 1));
    iVar2 = FUN_1078_484a(uVar3,uVar4);
    return iVar2;
  }
  switch((param_2[1] >> 1) - 5) {
  case 0:
  case 1:
  case 2:
    uVar3 = 0x40c;
    uVar4 = (uint)(param_2[3] >> 4);
    iVar2 = (param_2[1] >> 1) - 4;
    goto LAB_1078_456c;
  case 3:
    uVar7 = 0;
    uVar3 = 100;
    uVar6 = FUN_1010_0b0a(param_2[3] >> 4,0,DAT_10d8_4e10,DAT_10d8_4e12);
    local_8 = FUN_1010_0a70(uVar6,uVar3,uVar7);
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = *(int *)((undefined1 *)&DAT_10d8_4a1e + iVar2 * 2), iVar2 != 0)) {
      if (iVar2 < 1) {
        *param_1 = 0x316;
        FUN_1010_0b5c(&local_8,CONCAT11((char)((uint)iVar2 >> 8),-(char)iVar2));
      }
      else {
        *param_1 = 0x159;
        FUN_1010_0b7a(&local_8,iVar2);
      }
    }
    in_BX = FUN_1040_14f6(local_8);
    break;
  case 4:
    uVar4 = (uint)(*param_2 >> 1);
    uVar5 = 0;
    local_8._2_2_ = uVar4;
    if ((*param_2 & 0xfe) != 0) {
      do {
        iVar2 = FUN_1040_031a(3);
        uVar4 = uVar4 + iVar2;
        uVar5 = uVar5 + 1;
      } while (uVar5 < *param_2 >> 1);
    }
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = *(int *)((undefined1 *)&DAT_10d8_4a1e + iVar2 * 2), iVar2 != 0)) {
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
    goto LAB_1078_4834;
  case 9:
    bVar1 = param_2[3];
    uVar4 = (uint)(*param_2 >> 1);
    uVar5 = 0;
    local_8._2_2_ = uVar4;
    if ((*param_2 & 0xfe) != 0) {
      do {
        iVar2 = FUN_1040_031a(bVar1 >> 4);
        uVar4 = uVar4 + iVar2;
        uVar5 = uVar5 + 1;
      } while (uVar5 < *param_2 >> 1);
    }
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = *(int *)((undefined1 *)&DAT_10d8_4a1e + iVar2 * 2), iVar2 != 0)) {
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
    goto LAB_1078_4834;
  case 0x12:
  case 0x13:
  case 0x15:
    uVar4 = *(uint *)(param_3 + 2);
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = *(int *)((undefined1 *)&DAT_10d8_4a1e + iVar2 * 2), iVar2 != 0)) {
      if (iVar2 < 1) {
        *param_1 = 0x316;
        uVar4 = uVar4 << (-(byte)iVar2 & 0x1f);
      }
      else {
        *param_1 = 0x159;
        uVar4 = (int)uVar4 >> ((byte)iVar2 & 0x1f);
      }
    }
    goto LAB_1078_44de;
  case 0x16:
    uVar3 = 0x40e;
    uVar4 = *(uint *)(param_3 + 2);
    iVar2 = 1;
LAB_1078_456c:
    FUN_1068_03e0(0,0,iVar2,0x20,uVar4,uVar3);
    in_BX = FUN_1030_0546(0);
    break;
  case 0x1c:
    DAT_10d8_023a = 0x39;
    DAT_10d8_023c = 600;
    break;
  case 0x1e:
    bVar1 = param_2[3];
    uVar4 = (uint)(*param_2 >> 1);
    uVar5 = 0;
    local_8._2_2_ = uVar4;
    if ((*param_2 & 0xfe) != 0) {
      do {
        iVar2 = FUN_1040_031a(bVar1 >> 4);
        uVar4 = uVar4 + iVar2;
        uVar5 = uVar5 + 1;
      } while (uVar5 < *param_2 >> 1);
    }
    iVar2 = *(int *)((param_2[1] & 0xfe) + 0x73);
    if ((iVar2 != -1) && (iVar2 = *(int *)((undefined1 *)&DAT_10d8_4a1e + iVar2 * 2), iVar2 != 0)) {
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
LAB_1078_4834:
    in_BX = FUN_1068_1094(1,uVar5,-uVar4,iVar2);
  }
  return in_BX;
}


