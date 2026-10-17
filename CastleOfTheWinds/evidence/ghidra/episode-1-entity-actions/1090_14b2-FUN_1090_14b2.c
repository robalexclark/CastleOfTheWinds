// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:14b2; signature and types are provisional.
// Calls: [FUN_1090_1b1a, FUN_1058_0314, FUN_1090_18fe, FUN_1058_11ae, FUN_1058_1140]
// Callers: [FUN_1090_0874, FUN_1090_0b9a]

void __stdcall16far FUN_1090_14b2(int param_1)

{
  uint *puVar1;
  int iVar2;
  uint uVar3;
  int unaff_BP;
  int iVar4;
  uint uVar5;
  undefined2 *puVar6;
  undefined2 *puVar7;
  undefined2 local_c;
  undefined2 local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_6 = (uint)*(byte *)(param_1 + 0x16);
  local_8 = (uint)*(byte *)(param_1 + 0x17);
  iVar4 = 0;
  do {
    puVar7 = &local_a;
    puVar6 = &local_c;
    uVar5 = local_8;
    uVar3 = local_6;
    iVar2 = FUN_1058_0314(8);
    FUN_1058_11ae(iVar2 + 1,uVar5,uVar3,puVar6,puVar7);
    iVar2 = FUN_1090_1b1a(3,local_c,local_a,param_1);
    if (iVar2 != 0) break;
    iVar4 = iVar4 + 1;
  } while (iVar4 < 3);
  if (iVar4 == 3) {
    uVar3 = FUN_1058_1140(param_1,0x32);
    puVar1 = (uint *)(param_1 + 0xe);
    uVar5 = *puVar1;
    *puVar1 = *puVar1 + uVar3;
    *(int *)(param_1 + 0x10) = *(int *)(param_1 + 0x10) + (uint)CARRY2(uVar5,uVar3);
  }
  else {
    FUN_1090_18fe(local_c,local_a,param_1);
  }
  return;
}


