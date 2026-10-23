// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:17b0; signature and types are provisional.
// Calls: [FUN_1050_1cfc, FUN_1050_044a, FUN_1060_0000, FUN_1050_0326]
// Callers: [FUN_10c8_0ed2, FUN_1050_184a, FUN_1078_2206, FUN_1020_0af6, FUN_1078_5262, FUN_1050_0162]

undefined2 __stdcall16far FUN_1050_17b0(int *param_1,int *param_2)

{
  uint *puVar1;
  int *piVar2;
  uint uVar3;
  int iVar4;
  int iVar5;
  int unaff_BP;
  undefined2 local_12;
  undefined2 local_10;
  undefined2 local_e;
  undefined2 local_c;
  undefined1 local_a [2];
  uint local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar4 = *param_2;
  if (*(char *)(iVar4 + 1) != '\0') {
    local_8 = *(uint *)(iVar4 + 0x12);
    local_6 = *(int *)(iVar4 + 0x14);
    FUN_1060_0000(&local_12,&local_e,param_2);
    iVar5 = FUN_1050_0326(local_12,local_10,local_e,local_c,param_1);
    if (iVar5 == 0) {
      return 0;
    }
    iVar4 = *(int *)*(undefined2 *)(*param_1 + (uint)*(byte *)(iVar4 + 1) * 5 + 0x26);
    puVar1 = (uint *)(iVar4 + 0x12);
    uVar3 = *puVar1;
    *puVar1 = *puVar1 + local_8;
    piVar2 = (int *)(iVar4 + 0x14);
    *piVar2 = *piVar2 + local_6 + (uint)CARRY2(uVar3,local_8);
    FUN_1050_044a(local_a,1,local_12,local_10,local_e,local_c,param_1);
    FUN_1050_1cfc();
  }
  return 1;
}


