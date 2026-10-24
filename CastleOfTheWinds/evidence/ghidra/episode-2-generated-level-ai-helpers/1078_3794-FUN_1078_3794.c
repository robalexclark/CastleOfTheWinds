// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3794; signature and types are provisional.
// Calls: [FUN_1040_113e, FUN_1078_3cda, FUN_1078_3abe]
// Callers: [FUN_1078_3750, FUN_1078_3724]

void __stdcall16far FUN_1078_3794(undefined2 param_1,uint param_2,uint param_3,int param_4)

{
  uint *puVar1;
  uint uVar2;
  int iVar3;
  uint uVar4;
  uint uVar5;
  int iVar6;
  int iVar7;
  uint uVar8;
  int iVar9;
  
  uVar2 = (uint)*(byte *)(param_4 + 0x16);
  uVar5 = (uint)*(byte *)(param_4 + 0x17);
  iVar6 = param_3 - uVar2;
  iVar9 = param_2 - uVar5;
  if ((param_3 != uVar2) && (param_2 != uVar5)) {
    if (iVar6 < 1) {
      if (iVar6 < 0) {
        iVar7 = -1;
      }
      else {
        iVar7 = 0;
      }
    }
    else {
      iVar7 = 1;
    }
    uVar8 = iVar7 + uVar2;
    if (iVar9 < 1) {
      if (iVar9 < 0) {
        iVar7 = -1;
      }
      else {
        iVar7 = 0;
      }
    }
    else {
      iVar7 = 1;
    }
    iVar3 = FUN_1078_3cda(param_1,iVar7 + uVar5,uVar8,param_4);
    uVar4 = iVar7 + uVar5;
    if (iVar3 != 0) goto LAB_1078_3850;
  }
  if (param_3 != uVar2) {
    if (iVar6 < 1) {
      if (iVar6 < 0) {
        iVar7 = -1;
      }
      else {
        iVar7 = 0;
      }
    }
    else {
      iVar7 = 1;
    }
    uVar8 = iVar7 + uVar2;
    iVar7 = FUN_1078_3cda(param_1,uVar5,uVar8,param_4);
    uVar4 = uVar5;
    if (iVar7 != 0) goto LAB_1078_3850;
  }
  if (param_2 != uVar5) {
    if (iVar9 < 1) {
      if (iVar9 < 0) {
        iVar7 = -1;
      }
      else {
        iVar7 = 0;
      }
    }
    else {
      iVar7 = 1;
    }
    iVar3 = FUN_1078_3cda(param_1,iVar7 + uVar5,uVar2,param_4);
    uVar4 = iVar7 + uVar5;
    uVar8 = uVar2;
    if (iVar3 != 0) goto LAB_1078_3850;
  }
  if (param_3 != uVar2) {
    if (iVar6 < 1) {
      if (iVar6 < 0) {
        iVar7 = -1;
      }
      else {
        iVar7 = 0;
      }
    }
    else {
      iVar7 = 1;
    }
    if (iVar9 < 0) {
      iVar3 = -1;
    }
    else {
      iVar3 = 1;
    }
    uVar4 = iVar3 + uVar5;
    uVar8 = iVar7 + uVar2;
    iVar7 = FUN_1078_3cda(param_1,uVar4,uVar8,param_4);
    if (iVar7 != 0) goto LAB_1078_3850;
    if (iVar9 < 0) {
      iVar7 = 1;
    }
    else {
      iVar7 = -1;
    }
    iVar3 = FUN_1078_3cda(param_1,iVar7 + uVar5,uVar8,param_4);
    uVar4 = iVar7 + uVar5;
    if (iVar3 != 0) goto LAB_1078_3850;
  }
  if (param_2 != uVar5) {
    if (iVar9 < 1) {
      if (iVar9 < 0) {
        iVar9 = -1;
      }
      else {
        iVar9 = 0;
      }
    }
    else {
      iVar9 = 1;
    }
    if (iVar6 < 0) {
      iVar7 = -1;
    }
    else {
      iVar7 = 1;
    }
    uVar4 = iVar9 + uVar5;
    iVar9 = FUN_1078_3cda(param_1,uVar4,iVar7 + uVar2,param_4);
    uVar8 = iVar7 + uVar2;
    if (iVar9 == 0) {
      if (iVar6 < 0) {
        iVar6 = 1;
      }
      else {
        iVar6 = -1;
      }
      iVar9 = FUN_1078_3cda(param_1,uVar4,iVar6 + uVar2,param_4);
      uVar8 = iVar6 + uVar2;
      if (iVar9 == 0) goto LAB_1078_3964;
    }
LAB_1078_3850:
    FUN_1078_3abe(uVar4,uVar8,param_4);
    return;
  }
LAB_1078_3964:
  *(undefined1 *)(param_4 + 0x18) = 0xff;
  uVar5 = FUN_1040_113e(param_4,0x32);
  puVar1 = (uint *)(param_4 + 0xe);
  uVar2 = *puVar1;
  *puVar1 = *puVar1 + uVar5;
  *(int *)(param_4 + 0x10) = *(int *)(param_4 + 0x10) + (uint)CARRY2(uVar2,uVar5);
  return;
}


