// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:15d4; signature and types are provisional.
// Calls: [FUN_1090_1b1a, FUN_1090_18fe, FUN_1058_1140]
// Callers: [FUN_1090_1564, FUN_1090_1590]

void __stdcall16far FUN_1090_15d4(undefined2 param_1,uint param_2,uint param_3,int param_4)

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
    iVar3 = FUN_1090_1b1a(param_1,iVar7 + uVar5,uVar8,param_4);
    uVar4 = iVar7 + uVar5;
    if (iVar3 != 0) goto LAB_1090_1690;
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
    iVar7 = FUN_1090_1b1a(param_1,uVar5,uVar8,param_4);
    uVar4 = uVar5;
    if (iVar7 != 0) goto LAB_1090_1690;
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
    iVar3 = FUN_1090_1b1a(param_1,iVar7 + uVar5,uVar2,param_4);
    uVar4 = iVar7 + uVar5;
    uVar8 = uVar2;
    if (iVar3 != 0) goto LAB_1090_1690;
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
    iVar7 = FUN_1090_1b1a(param_1,uVar4,uVar8,param_4);
    if (iVar7 != 0) goto LAB_1090_1690;
    if (iVar9 < 0) {
      iVar7 = 1;
    }
    else {
      iVar7 = -1;
    }
    iVar3 = FUN_1090_1b1a(param_1,iVar7 + uVar5,uVar8,param_4);
    uVar4 = iVar7 + uVar5;
    if (iVar3 != 0) goto LAB_1090_1690;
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
    iVar9 = FUN_1090_1b1a(param_1,uVar4,iVar7 + uVar2,param_4);
    uVar8 = iVar7 + uVar2;
    if (iVar9 == 0) {
      if (iVar6 < 0) {
        iVar6 = 1;
      }
      else {
        iVar6 = -1;
      }
      iVar9 = FUN_1090_1b1a(param_1,uVar4,iVar6 + uVar2,param_4);
      uVar8 = iVar6 + uVar2;
      if (iVar9 == 0) goto LAB_1090_17a4;
    }
LAB_1090_1690:
    FUN_1090_18fe(uVar4,uVar8,param_4);
    return;
  }
LAB_1090_17a4:
  *(undefined1 *)(param_4 + 0x18) = 0xff;
  uVar5 = FUN_1058_1140(param_4,0x32);
  puVar1 = (uint *)(param_4 + 0xe);
  uVar2 = *puVar1;
  *puVar1 = *puVar1 + uVar5;
  *(int *)(param_4 + 0x10) = *(int *)(param_4 + 0x10) + (uint)CARRY2(uVar2,uVar5);
  return;
}


