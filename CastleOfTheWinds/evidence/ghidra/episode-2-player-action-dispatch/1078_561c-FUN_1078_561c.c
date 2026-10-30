// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:561c; signature and types are provisional.
// Calls: [FUN_1060_0e44, FUN_1040_031a, FUN_1030_00ca, FUN_1078_5578, FUN_1048_4fd4]
// Callers: [FUN_1028_14c2]

void __stdcall16far FUN_1078_561c(int param_1,int param_2,int param_3)

{
  byte bVar1;
  int iVar2;
  undefined2 uVar3;
  int iVar4;
  uint uVar5;
  int unaff_BP;
  int *piVar6;
  int iVar7;
  undefined1 *puVar8;
  undefined1 local_10e [256];
  uint local_e;
  undefined2 local_c;
  int local_a;
  int *local_8;
  byte local_5;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar2 = FUN_1040_031a(2);
  if (iVar2 != 0) {
    local_a = 0;
    if (param_1 == 0) {
      if (param_2 < 5) {
        local_5 = 0x10;
      }
      else if (param_2 < 0xd) {
        local_5 = 0x20;
      }
      else {
        local_5 = 0x40;
      }
    }
    else {
      local_5 = 0x80;
    }
    if ((int *)*(int *)(*DAT_10d8_4ef0 + 0x35) == (int *)0x0) {
      bVar1 = 2;
    }
    else {
      bVar1 = FUN_1060_0e44(*(undefined1 *)(*(int *)*(int *)(*DAT_10d8_4ef0 + 0x35) + 1));
    }
    local_5 = local_5 | bVar1;
    local_e = *(uint *)((uint)*(byte *)(param_3 + 1) * 0x12 + 0xcd);
    local_8 = (int *)0x5815;
    local_c = 0x28;
    iVar2 = 0x5815;
    iVar4 = 0x28;
    iVar7 = local_a;
    do {
      if (((*(byte *)(iVar2 + 2) & local_5) == local_5) &&
         ((*(uint *)(iVar2 + 3) & local_e) == *(uint *)(iVar2 + 3))) {
        iVar7 = iVar7 + 1;
      }
      iVar2 = iVar2 + 5;
      iVar4 = iVar4 + -1;
    } while (iVar4 != 0);
    if (iVar7 != 0) {
      iVar2 = FUN_1040_031a(iVar7);
      local_8 = (int *)0x5815;
      local_c = 0;
      piVar6 = (int *)0x5815;
      uVar5 = 0;
      do {
        iVar4 = iVar2;
        if ((((*(byte *)(piVar6 + 1) & local_5) == local_5) &&
            ((*(uint *)((int)piVar6 + 3) & local_e) == *(uint *)((int)piVar6 + 3))) &&
           (iVar4 = iVar2 + -1, iVar2 == 0)) {
          iVar7 = *piVar6;
          local_8 = piVar6;
          break;
        }
        piVar6 = (int *)((int)piVar6 + 5);
        uVar5 = uVar5 + 1;
        iVar7 = local_a;
        iVar2 = iVar4;
      } while (uVar5 < 0x28);
      goto LAB_1078_572f;
    }
  }
  iVar7 = 0x1e;
LAB_1078_572f:
  puVar8 = local_10e;
  uVar3 = FUN_1078_5578(0,*(undefined1 *)(param_3 + 1));
  uVar3 = FUN_1048_4fd4(0,0,0,0,uVar3,iVar7,puVar8);
  FUN_1030_00ca(0,uVar3);
  return;
}


