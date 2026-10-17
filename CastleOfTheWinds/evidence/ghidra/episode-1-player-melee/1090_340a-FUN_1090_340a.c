// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:340a; signature and types are provisional.
// Calls: [FUN_1058_0314, FUN_1078_0e44, FUN_1090_30a4, FUN_1060_4d72, FUN_1048_00ca]
// Callers: [FUN_1040_125a]

void __stdcall16far FUN_1090_340a(int param_1)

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
  uStack_4 = 0x10f8;
  iVar2 = FUN_1058_0314(2);
  if (iVar2 != 0) {
    iVar2 = 0;
    local_c = *(uint *)((uint)*(byte *)(param_1 + 1) * 0x12 + 0xcd);
    if ((int *)*(int *)(*DAT_10f8_4dea + 0x35) == (int *)0x0) {
      bVar1 = 2;
    }
    else {
      bVar1 = FUN_1078_0e44(*(undefined1 *)(*(int *)*(int *)(*DAT_10f8_4dea + 0x35) + 1));
    }
    local_8 = CONCAT11(bVar1,(undefined1)local_8);
    local_6 = (undefined2 *)0x3292;
    local_a = 0x23;
    iVar7 = 0x3292;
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
      iVar2 = FUN_1058_0314(iVar2);
      local_6 = (undefined2 *)0x3292;
      local_a = 0;
      puVar8 = (undefined2 *)0x3292;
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
      goto LAB_1090_34ef;
    }
  }
  uVar4 = 0x1f;
LAB_1090_34ef:
  puVar9 = local_10c;
  uVar3 = FUN_1090_30a4(0,*(undefined1 *)(param_1 + 1));
  uVar4 = FUN_1060_4d72(0,0,0,0,uVar3,uVar4,puVar9);
  FUN_1048_00ca(0,uVar4);
  return;
}


