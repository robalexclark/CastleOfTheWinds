// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:2d50; signature and types are provisional.
// Calls: [FUN_1048_4fd4, FUN_1040_113e, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1088_1504, FUN_1078_1142, FUN_1078_4204, FUN_1090_2662, FUN_1078_5578, FUN_1030_00ca, FUN_1040_1176, FUN_1040_031a, FUN_1080_1bf0]
// Callers: [FUN_1078_0ed4]

int __stdcall16far
FUN_1078_2d50(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  uint *puVar1;
  int iVar2;
  uint uVar3;
  int iVar4;
  int *piVar5;
  uint uVar6;
  int unaff_BP;
  undefined2 uVar7;
  undefined2 uVar8;
  undefined1 *puVar9;
  int *piVar10;
  undefined1 local_166 [256];
  undefined1 local_66 [80];
  undefined2 local_16;
  undefined2 local_14;
  uint local_12;
  uint local_10;
  uint local_e;
  uint local_c;
  int local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar7 = 0x32f0;
  piVar10 = param_5;
  iVar2 = LOCALLOCK();
  local_6 = (uint)*(byte *)(iVar2 + 1) * 0x12 + 0xbd;
  local_c = (uint)*(byte *)(iVar2 + 0x16);
  local_e = (uint)*(byte *)(iVar2 + 0x17);
  local_a = 0;
  if (param_4 == 1) {
    uVar3 = FUN_1040_1176(local_e,local_c,DAT_10d8_4e23,DAT_10d8_4e22);
    uVar7 = 0x1088;
    local_8 = FUN_1088_1504(local_e,local_c,DAT_10d8_4e23,DAT_10d8_4e22);
    if ((*(int *)(iVar2 + 2) < *(int *)(iVar2 + 4)) &&
       (*(int *)(iVar2 + 2) = *(int *)(iVar2 + 2) + 1, *(int *)(iVar2 + 2) < *(int *)(iVar2 + 4))) {
      *(int *)(iVar2 + 2) = *(int *)(iVar2 + 2) + 1;
    }
    if ((((*(byte *)(iVar2 + 10) & 1) == 0) && (uVar7 = 0x1078, uVar3 < *(byte *)(local_6 + 4))) &&
       (local_8 != 0)) {
      uVar7 = 0x1040;
      iVar4 = FUN_1040_031a(2);
      if (iVar4 != 0) {
        *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) | 1;
      }
    }
    uVar6 = DAT_10d8_3d0c;
    if (((*(uint *)(iVar2 + 0x10) <= DAT_10d8_3d0c) &&
        ((*(uint *)(iVar2 + 0x10) < DAT_10d8_3d0c || (*(uint *)(iVar2 + 0xe) < DAT_10d8_3d0a)))) &&
       ((*(byte *)(iVar2 + 10) & 1) != 0)) {
      *(undefined1 *)(*param_5 + 0x1a) = 0;
      if (uVar3 == 1) {
        uVar7 = 0x1040;
        uVar3 = FUN_1040_031a(100);
        if (uVar3 < 0x14) {
          local_16 = 0x206;
          local_14 = 0x6100;
          FUN_1078_4204(1,&local_16,iVar2);
          local_a = 1;
          goto LAB_1078_2e7b;
        }
      }
      if (((*(int *)(iVar2 + 0x1e) == 0) && (local_8 != 0)) && ((*(byte *)(iVar2 + 10) & 0x80) != 0)
         ) {
        uVar7 = 0x1040;
        uVar3 = FUN_1040_031a(100);
        if (uVar3 < 10) {
          *(undefined2 *)(iVar2 + 0x1e) = 1;
          uVar3 = FUN_1040_031a(100);
          if (uVar3 < 0x46) {
            puVar9 = local_166;
            uVar8 = 0x62;
            uVar7 = FUN_1078_5578(0,*(undefined1 *)(iVar2 + 1));
            FUN_1048_4fd4(0,0,0,0,uVar7,uVar8,puVar9);
            FUN_1030_00ca(1,local_166);
            uVar3 = FUN_1040_031a(100);
            if (uVar3 < 0x3c) {
              local_10 = local_c;
              local_12 = local_e;
              piVar5 = (int *)FUN_1080_1bf0(&local_12,&local_10,0x76,0xe);
              *(byte *)(*piVar5 + 10) = *(byte *)(*piVar5 + 10) & 0xf7;
              *(undefined1 *)(*piVar5 + 0x18) = DAT_10d8_4e22;
              *(undefined1 *)(*piVar5 + 0x19) = DAT_10d8_4e23;
              FUN_1090_2662(0x76,local_12,local_10);
              *(undefined2 *)(*piVar5 + 0x1e) = 1;
              local_10 = local_c;
              local_12 = local_e;
              piVar5 = (int *)FUN_1080_1bf0(&local_12,&local_10,0x76,0xe);
              *(byte *)(*piVar5 + 10) = *(byte *)(*piVar5 + 10) & 0xf7;
              *(undefined1 *)(*piVar5 + 0x18) = DAT_10d8_4e22;
              *(undefined1 *)(*piVar5 + 0x19) = DAT_10d8_4e23;
              uVar7 = 0x76;
              uVar3 = local_12;
              uVar6 = local_10;
            }
            else {
              piVar5 = (int *)FUN_1080_1bf0(&local_e,&local_c,0x79,0xe);
              *(byte *)(*piVar5 + 10) = *(byte *)(*piVar5 + 10) & 0xf7;
              *(undefined1 *)(*piVar5 + 0x18) = DAT_10d8_4e22;
              *(undefined1 *)(*piVar5 + 0x19) = DAT_10d8_4e23;
              uVar7 = 0x79;
              uVar3 = local_e;
              uVar6 = local_c;
            }
            FUN_1090_2662(uVar7,uVar3,uVar6);
            *(undefined2 *)(*piVar5 + 0x1e) = 1;
            local_a = 2;
          }
          uVar7 = 0x1040;
          uVar6 = FUN_1040_113e(iVar2,0x32);
          puVar1 = (uint *)(iVar2 + 0xe);
          uVar3 = *puVar1;
          *puVar1 = *puVar1 + uVar6;
          *(int *)(iVar2 + 0x10) = *(int *)(iVar2 + 0x10) + (uint)CARRY2(uVar3,uVar6);
        }
      }
LAB_1078_2e7b:
      LOCALUNLOCK(uVar7,param_5,piVar10);
      if (local_a != 0) {
        return local_a;
      }
      iVar2 = FUN_1078_1142(param_1,param_2,param_3,param_4,param_5);
      return iVar2;
    }
    *(uint *)(iVar2 + 0xe) = DAT_10d8_3d0a;
    *(uint *)(iVar2 + 0x10) = uVar6;
  }
  else if (param_4 == 2) {
    puVar9 = local_66;
    uVar8 = 0x1d;
    uVar7 = FUN_1078_5578(0,*(undefined1 *)(iVar2 + 1));
    uVar8 = FUN_1048_4fd4(0,0,0,0,uVar7,uVar8,puVar9);
    uVar7 = 0x1030;
    FUN_1030_00ca(0,uVar8);
  }
  else if (param_4 == 3) goto LAB_1078_2e7b;
  LOCALUNLOCK(uVar7,param_5,piVar10);
  return 0;
}


