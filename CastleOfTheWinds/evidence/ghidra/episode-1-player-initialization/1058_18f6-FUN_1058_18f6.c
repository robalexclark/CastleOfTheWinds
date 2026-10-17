// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:18f6; signature and types are provisional.
// Calls: [FUN_1068_0326, FUN_1068_0000, FUN_1070_20d8, FUN_1020_1c96, FUN_1068_044a, FUN_1068_0066, FUN_1068_0162, FUN_1048_0298]
// Callers: [FUN_1058_19e0, FUN_1008_3168]

void __stdcall16far FUN_1058_18f6(int param_1,uint param_2,int param_3)

{
  uint *puVar1;
  int *piVar2;
  uint uVar3;
  int *piVar4;
  undefined2 uVar5;
  int iVar6;
  int unaff_BP;
  undefined1 local_a [2];
  int local_8;
  int *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  piVar4 = (int *)*(int *)(*DAT_10f8_4dea + 0x71);
  if (piVar4 == (int *)0x0) {
    uVar5 = 0x32f;
  }
  else {
    local_6 = (int *)*(int *)(*piVar4 + param_1 * 5 + 0x2b);
    if (local_6 == (int *)0x0) {
      return;
    }
    iVar6 = FUN_1068_0326(param_2,param_3,param_2,param_3,piVar4);
    if (iVar6 != 0) {
      iVar6 = *local_6;
      puVar1 = (uint *)(iVar6 + 0x12);
      uVar3 = *puVar1;
      *puVar1 = *puVar1 + param_2;
      piVar2 = (int *)(iVar6 + 0x14);
      *piVar2 = *piVar2 + param_3 + (uint)CARRY2(uVar3,param_2);
      FUN_1068_044a(local_a,1,param_2,param_3,param_2,param_3,piVar4);
      FUN_1020_1c96();
      return;
    }
    uVar5 = 0x32e;
  }
  FUN_1048_0298(1,uVar5);
  uVar5 = FUN_1068_0000(1);
  FUN_1070_20d8(param_2,param_3,param_1 + 1,uVar5);
  local_8 = *(int *)(*DAT_10f8_4dea + 0x6c);
  if (local_8 == 0) {
    FUN_1048_0298(1,0x1db);
  }
  else {
    iVar6 = FUN_1068_0162(1,0xffff,local_8,uVar5);
    if (iVar6 != 0) {
      return;
    }
  }
  FUN_1068_0066(uVar5);
  return;
}


