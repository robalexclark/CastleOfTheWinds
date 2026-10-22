// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:58de; signature and types are provisional.
// Calls: [FUN_1040_031a, FUN_1078_5578, FUN_1030_00ca, FUN_1048_4fd4, FUN_1060_0e44]
// Callers: [FUN_1028_127e]

void __stdcall16far FUN_1078_58de(int param_1)

{
  byte bVar1;
  int iVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  int iVar5;
  uint uVar6;
  int unaff_BP;
  int iVar7;
  undefined2 *puVar8;
  undefined1 *puVar9;
  undefined1 local_10c [256];
  uint local_c;
  undefined2 local_a;
  undefined2 local_8;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar2 = FUN_1040_031a(2);
  if (iVar2 != 0) {
    iVar2 = 0;
    local_c = *(uint *)((uint)*(byte *)(param_1 + 1) * 0x12 + 0xcd);
    if ((int *)*(int *)(*DAT_10d8_4ef0 + 0x35) == (int *)0x0) {
      bVar1 = 2;
    }
    else {
      bVar1 = FUN_1060_0e44(*(undefined1 *)(*(int *)*(int *)(*DAT_10d8_4ef0 + 0x35) + 1));
    }
    local_8 = CONCAT11(bVar1,(undefined1)local_8);
    local_6 = (undefined2 *)0x5766;
    local_a = 0x23;
    iVar7 = 0x5766;
    iVar5 = 0x23;
    do {
      if (((*(byte *)(iVar7 + 2) & bVar1) == bVar1) &&
         ((*(uint *)(iVar7 + 3) & local_c) == *(uint *)(iVar7 + 3))) {
        iVar2 = iVar2 + 1;
      }
      iVar7 = iVar7 + 5;
      iVar5 = iVar5 + -1;
    } while (iVar5 != 0);
    if (iVar2 != 0) {
      iVar2 = FUN_1040_031a(iVar2);
      local_6 = (undefined2 *)0x5766;
      local_a = 0;
      puVar8 = (undefined2 *)0x5766;
      uVar6 = 0;
      do {
        iVar7 = iVar2;
        if ((((*(byte *)(puVar8 + 1) & local_8._1_1_) == local_8._1_1_) &&
            ((*(uint *)((int)puVar8 + 3) & local_c) == *(uint *)((int)puVar8 + 3))) &&
           (iVar7 = iVar2 + -1, iVar2 == 0)) {
          uVar4 = *puVar8;
          local_6 = puVar8;
          break;
        }
        puVar8 = (undefined2 *)((int)puVar8 + 5);
        uVar6 = uVar6 + 1;
        uVar4 = local_8;
        iVar2 = iVar7;
      } while (uVar6 < 0x23);
      goto LAB_1078_59c3;
    }
  }
  uVar4 = 0x1f;
LAB_1078_59c3:
  puVar9 = local_10c;
  uVar3 = FUN_1078_5578(0,*(undefined1 *)(param_1 + 1));
  uVar4 = FUN_1048_4fd4(0,0,0,0,uVar3,uVar4,puVar9);
  FUN_1030_00ca(0,uVar4);
  return;
}


