// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:1d60; signature and types are provisional.
// Calls: [FUN_1040_1176, FUN_1048_4fd4, FUN_1030_00ca, FUN_1078_5578, KERNEL::LOCALLOCK, FUN_1040_1266, FUN_1040_1c94, FUN_1040_031a, KERNEL::LOCALUNLOCK, FUN_1078_1142, FUN_1040_1c6a, FUN_1078_499e, FUN_1088_1504]
// Callers: [FUN_1078_0ed4]

int __stdcall16far
FUN_1078_1d60(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  undefined1 uVar1;
  int iVar2;
  int iVar3;
  int unaff_BP;
  uint uVar4;
  int iVar5;
  undefined2 uVar6;
  undefined2 uVar7;
  undefined1 *puVar8;
  int *piVar9;
  undefined1 local_de [128];
  undefined1 local_5e [80];
  int local_e;
  uint local_c;
  int local_a;
  int local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar6 = 0x32f0;
  piVar9 = param_5;
  iVar2 = LOCALLOCK();
  local_8 = (uint)*(byte *)(iVar2 + 1) * 0x12 + 0xbd;
  uVar1 = *(undefined1 *)(iVar2 + 0x16);
  local_6 = (uint)*(byte *)(iVar2 + 0x17);
  local_e = 0;
  if (param_4 != 1) {
    if (param_4 == 2) {
      puVar8 = local_5e;
      uVar7 = 0x1d;
      uVar6 = FUN_1078_5578(0,*(undefined1 *)(iVar2 + 1));
      uVar7 = FUN_1048_4fd4(0,0,0,0,uVar6,uVar7,puVar8);
      uVar6 = 0x1030;
      FUN_1030_00ca(0,uVar7);
LAB_1078_1fe2:
      LOCALUNLOCK(uVar6,param_5,piVar9);
      return 0;
    }
    if (param_4 != 3) goto LAB_1078_1fe2;
    goto LAB_1078_1f4b;
  }
  local_c = FUN_1040_1176(local_6,uVar1,DAT_10d8_4e23,DAT_10d8_4e22);
  uVar6 = 0x1088;
  local_a = FUN_1088_1504(local_6,uVar1,DAT_10d8_4e23,DAT_10d8_4e22);
  *(undefined1 *)(*param_5 + 0x1a) = 0;
  if ((((*(uint *)(iVar2 + 10) & 0x201) == 0) && (uVar6 = 0x1078, local_c < *(byte *)(local_8 + 4)))
     && (local_a != 0)) {
    uVar6 = 0x1040;
    iVar3 = FUN_1040_031a(2);
    if (iVar3 != 0) {
      *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) | 1;
    }
  }
  uVar4 = DAT_10d8_3d0c;
  if (((DAT_10d8_3d0c < *(uint *)(iVar2 + 0x10)) ||
      ((DAT_10d8_3d0c <= *(uint *)(iVar2 + 0x10) && (DAT_10d8_3d0a <= *(uint *)(iVar2 + 0xe))))) ||
     ((*(byte *)(iVar2 + 10) & 1) == 0)) {
    *(uint *)(iVar2 + 0xe) = DAT_10d8_3d0a;
    *(uint *)(iVar2 + 0x10) = uVar4;
    goto LAB_1078_1fe2;
  }
  uVar6 = 0x1078;
  if ((local_c < *(byte *)(local_8 + 4)) && (local_a != 0)) {
    uVar6 = 0x1040;
    iVar3 = FUN_1040_1266(local_6,uVar1);
    if ((iVar3 == 0) && ((*(byte *)(iVar2 + 10) & 0x80) == 0)) goto LAB_1078_1f62;
    if (*(uint *)(iVar2 + 0x20) < 10) {
      if (*(int *)(iVar2 + 0x20) != 0) {
        uVar6 = 0x1040;
        iVar3 = FUN_1040_031a(4);
        if (iVar3 != 0) {
          uVar4 = *(uint *)(iVar2 + 0x1e);
          if ((uVar4 & 0x200) == 0) {
            if (((*(int *)(iVar2 + 2) < 10) && (local_a != 0)) && ((uVar4 & 0x100) != 0)) {
              local_6 = 8;
            }
            else if (*(int *)(iVar2 + 2) < 0x19) {
              if ((local_c == 1) && ((uVar4 & 8) != 0)) {
                local_6 = 3;
              }
              else if ((uVar4 & 0x80) == 0) {
                local_6 = 0xffff;
                if ((uVar4 & 4) != 0) {
                  local_6 = 2;
                }
              }
              else {
                local_6 = 7;
              }
            }
            else {
              local_6 = 0xffff;
            }
          }
          else {
            local_6 = 9;
            *(byte *)(iVar2 + 0x1f) = *(byte *)(iVar2 + 0x1f) & 0xfd;
          }
          if (local_6 == 0xffff) {
            uVar4 = uVar4 & 0xfff8;
            uVar6 = FUN_1040_1c6a(uVar4);
            iVar3 = FUN_1040_031a(uVar6);
            local_6 = FUN_1040_1c94(iVar3 + 1,uVar4);
          }
          puVar8 = local_de;
          uVar7 = 0x3f;
          uVar6 = FUN_1078_5578(0,*(undefined1 *)(iVar2 + 1));
          FUN_1048_4fd4(0,0,0,*(undefined2 *)(local_6 * 2 + 0xad8),uVar6,uVar7,puVar8);
          uVar6 = 0x1030;
          FUN_1030_00ca(1,local_de);
          iVar5 = 1;
          iVar3 = FUN_1078_499e(local_6,iVar2);
          if (iVar3 != 0) {
            iVar5 = 3;
          }
          *(int *)(iVar2 + 0x20) = *(int *)(iVar2 + 0x20) + -1;
          local_e = iVar5;
        }
      }
      goto LAB_1078_1f4b;
    }
  }
  else {
LAB_1078_1f62:
    if (0x18 < *(int *)(iVar2 + 2)) goto LAB_1078_1f4b;
    iVar3 = -1;
    if (*(uint *)(iVar2 + 0x20) < 2) goto LAB_1078_1f4b;
    if ((*(uint *)(iVar2 + 0x1e) & 0x80) == 0) {
      if ((*(uint *)(iVar2 + 0x1e) & 4) != 0) {
        iVar3 = 2;
      }
    }
    else {
      iVar3 = 7;
    }
    if (iVar3 == -1) goto LAB_1078_1f4b;
    FUN_1078_499e(iVar3,iVar2);
  }
  *(int *)(iVar2 + 0x20) = *(int *)(iVar2 + 0x20) + -1;
LAB_1078_1f4b:
  LOCALUNLOCK(uVar6,param_5,piVar9);
  if (local_e == 0) {
    local_e = FUN_1078_1142(param_1,param_2,param_3,param_4,param_5);
  }
  return local_e;
}


