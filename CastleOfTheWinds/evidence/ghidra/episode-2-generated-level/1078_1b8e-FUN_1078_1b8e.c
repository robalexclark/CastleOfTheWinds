// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:1b8e; signature and types are provisional.
// Calls: [FUN_1078_5578, FUN_1048_4fd4, FUN_1078_4204, FUN_1040_1266, FUN_1030_00ca, KERNEL::LOCALLOCK, FUN_1040_1176, FUN_1088_1504, KERNEL::LOCALUNLOCK, FUN_1040_031a, FUN_1088_1d14, FUN_1078_1142]
// Callers: [FUN_1078_0ed4]

int __stdcall16far
FUN_1078_1b8e(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  undefined1 uVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  int unaff_BP;
  undefined2 uVar5;
  undefined2 uVar6;
  undefined1 *puVar7;
  int *piVar8;
  undefined1 local_62 [80];
  undefined2 local_12;
  undefined2 local_10;
  int local_e;
  int local_c;
  int local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar5 = 0x32f0;
  piVar8 = param_5;
  iVar3 = LOCALLOCK();
  local_c = (uint)*(byte *)(iVar3 + 1) * 0x12 + 0xbd;
  uVar1 = *(undefined1 *)(iVar3 + 0x16);
  local_6 = (uint)*(byte *)(iVar3 + 0x17);
  local_e = 0;
  if (param_4 == 1) {
    local_8 = FUN_1040_1176(local_6,uVar1,DAT_10d8_4e23,DAT_10d8_4e22);
    uVar5 = 0x1088;
    local_a = FUN_1088_1504(local_6,uVar1,DAT_10d8_4e23,DAT_10d8_4e22);
    if ((((*(uint *)(iVar3 + 10) & 0x201) == 0) &&
        (uVar5 = 0x1078, local_8 < *(byte *)(local_c + 4))) && (local_a != 0)) {
      uVar5 = 0x1040;
      iVar4 = FUN_1040_031a(2);
      if (iVar4 != 0) {
        *(byte *)(iVar3 + 10) = *(byte *)(iVar3 + 10) | 1;
      }
    }
    uVar2 = DAT_10d8_3d0c;
    if (((*(uint *)(iVar3 + 0x10) <= DAT_10d8_3d0c) &&
        ((*(uint *)(iVar3 + 0x10) < DAT_10d8_3d0c || (*(uint *)(iVar3 + 0xe) < DAT_10d8_3d0a)))) &&
       ((*(byte *)(iVar3 + 10) & 1) != 0)) {
      *(undefined1 *)(*param_5 + 0x1a) = 0;
      uVar5 = 0x1078;
      if ((local_8 < *(byte *)(local_c + 4)) && (local_a != 0)) {
        uVar5 = 0x1040;
        iVar4 = FUN_1040_1266(local_6,uVar1);
        if (((iVar4 != 0) || ((*(byte *)(iVar3 + 10) & 0x80) != 0)) && (*(int *)(iVar3 + 0x1e) != 0)
           ) {
          uVar5 = 0x1040;
          iVar4 = FUN_1040_031a(3);
          if (iVar4 != 0) {
            local_12 = 0x3f02;
            local_10 = 0x6600;
            uVar5 = 0x1088;
            FUN_1088_1d14(iVar3);
            FUN_1078_4204(1,&local_12,iVar3);
            *(int *)(iVar3 + 0x1e) = *(int *)(iVar3 + 0x1e) + -1;
            local_e = 1;
          }
        }
      }
LAB_1078_1cd5:
      LOCALUNLOCK(uVar5,param_5,piVar8);
      if (local_e != 0) {
        return local_e;
      }
      iVar3 = FUN_1078_1142(param_1,param_2,param_3,param_4,param_5);
      return iVar3;
    }
    *(uint *)(iVar3 + 0xe) = DAT_10d8_3d0a;
    *(uint *)(iVar3 + 0x10) = uVar2;
  }
  else if (param_4 == 2) {
    puVar7 = local_62;
    uVar6 = 0x1d;
    uVar5 = FUN_1078_5578(0,*(undefined1 *)(iVar3 + 1));
    uVar6 = FUN_1048_4fd4(0,0,0,0,uVar5,uVar6,puVar7);
    uVar5 = 0x1030;
    FUN_1030_00ca(0,uVar6);
  }
  else if (param_4 == 3) goto LAB_1078_1cd5;
  LOCALUNLOCK(uVar5,param_5,piVar8);
  return 0;
}


