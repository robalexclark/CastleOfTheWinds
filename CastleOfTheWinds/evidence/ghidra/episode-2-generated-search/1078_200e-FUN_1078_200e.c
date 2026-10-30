// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:200e; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1078_1142, FUN_1040_1176, FUN_1048_4fd4, FUN_1030_00ca, FUN_1050_0572, FUN_1078_5578, KERNEL::LOCALLOCK, FUN_1078_4204, FUN_1088_1504, FUN_1040_031a]
// Callers: [FUN_1078_0ed4]

int __stdcall16far
FUN_1078_200e(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  uint *puVar1;
  uint uVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  int unaff_BP;
  uint *puVar6;
  undefined2 uVar7;
  undefined2 unaff_SS;
  uint uVar8;
  undefined2 uVar9;
  undefined1 *puVar10;
  int *piVar11;
  undefined1 local_64 [80];
  uint local_14;
  uint local_12;
  int local_10;
  int local_e;
  int local_c;
  uint local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar7 = 0x32f0;
  uVar8 = 0x2025;
  piVar11 = param_5;
  iVar3 = LOCALLOCK();
  local_c = (uint)*(byte *)(iVar3 + 1) * 0x12 + 0xbd;
  uVar4 = (uint)*(byte *)(iVar3 + 0x16);
  local_8 = (uint)*(byte *)(iVar3 + 0x17);
  local_10 = 0;
  if (param_4 == 1) {
    local_a = FUN_1040_1176(local_8,uVar4,DAT_10d8_4e23,DAT_10d8_4e22);
    uVar8 = (uint)DAT_10d8_4e23;
    uVar7 = 0x1088;
    local_e = FUN_1088_1504(local_8,uVar4,uVar8,DAT_10d8_4e22);
    if ((((*(byte *)(iVar3 + 10) & 1) == 0) && (uVar7 = 0x1078, local_a < *(byte *)(local_c + 4)))
       && (local_e != 0)) {
      uVar8 = 0x1078;
      uVar7 = 0x1040;
      iVar5 = FUN_1040_031a(2);
      if (iVar5 != 0) {
        *(byte *)(iVar3 + 10) = *(byte *)(iVar3 + 10) | 1;
      }
    }
    uVar2 = DAT_10d8_3d0c;
    if (((*(uint *)(iVar3 + 0x10) <= DAT_10d8_3d0c) &&
        ((*(uint *)(iVar3 + 0x10) < DAT_10d8_3d0c || (*(uint *)(iVar3 + 0xe) < DAT_10d8_3d0a)))) &&
       ((*(byte *)(iVar3 + 10) & 1) != 0)) {
      local_6 = (uint)*(byte *)((uVar4 * 0x40 + local_8) * 3 + 0xcf4);
      *(undefined1 *)(*param_5 + 0x1a) = 0;
      if (local_6 != 0) {
        puVar6 = (undefined2 *)&DAT_10d8_4a66 + local_6;
        uVar9 = 0x32f0;
        iVar5 = LOCALLOCK(uVar7,*puVar6,piVar11);
        if (*(int *)(iVar5 + 2) != 0) {
          if (*(int *)(iVar3 + 8) == 0) {
            *(undefined2 *)(iVar3 + 8) = *(undefined2 *)(iVar5 + 2);
          }
          else {
            uVar9 = 0x1050;
            FUN_1050_0572(*(undefined2 *)(iVar3 + 8),*(undefined2 *)(iVar5 + 2));
          }
          *(undefined2 *)(iVar5 + 2) = 0;
        }
        uVar8 = *puVar6;
        uVar7 = 0x32f0;
        LOCALUNLOCK(uVar9,uVar8);
      }
      if (local_a == 1) {
        uVar7 = 0x1040;
        iVar5 = FUN_1040_031a(3);
        if ((iVar5 == 0) && (DAT_10d8_4a4a == 0)) {
          puVar6 = &local_14;
          for (iVar5 = 4; iVar5 != 0; iVar5 = iVar5 + -1) {
            puVar1 = puVar6;
            puVar6 = (uint *)((int)puVar6 + 1);
            *(undefined1 *)puVar1 = 0;
          }
          local_10 = 1;
          local_14 = local_14 & 0x1ff | 0x4201;
          local_12 = local_12 & 0xf1ff | 0x100;
          FUN_1078_4204(1,&local_14,iVar3);
        }
      }
LAB_1078_217d:
      LOCALUNLOCK(uVar7,param_5,uVar8);
      if (local_10 != 0) {
        return local_10;
      }
      iVar3 = FUN_1078_1142(param_1,param_2,param_3,param_4,param_5);
      return iVar3;
    }
    *(uint *)(iVar3 + 0xe) = DAT_10d8_3d0a;
    *(uint *)(iVar3 + 0x10) = uVar2;
  }
  else if (param_4 == 2) {
    puVar10 = local_64;
    uVar9 = 0x1d;
    uVar7 = FUN_1078_5578(0,*(undefined1 *)(iVar3 + 1));
    uVar9 = FUN_1048_4fd4(0,0,0,0,uVar7,uVar9,puVar10);
    uVar7 = 0x1030;
    FUN_1030_00ca(0,uVar9);
  }
  else if (param_4 == 3) goto LAB_1078_217d;
  LOCALUNLOCK(uVar7,param_5);
  return 0;
}


