// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:06d2; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1050_044a, FUN_1050_1cfc, FUN_1060_0000, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1020_0e2e, FUN_1040_1afe, FUN_1040_1bac, FUN_1070_0a1a, FUN_10c8_0ed2, FUN_1070_038c, FUN_1078_2206, FUN_1028_127e, FUN_1020_0af6, FUN_1078_5262, FUN_1070_0466, FUN_1050_1538]

void __stdcall16far FUN_1050_06d2(int param_1,undefined2 param_2,int *param_3)

{
  undefined2 *puVar1;
  undefined2 *puVar2;
  int *piVar3;
  uint uVar4;
  uint uVar5;
  int unaff_BP;
  undefined2 *puVar6;
  undefined2 *puVar7;
  undefined2 uVar8;
  undefined2 local_12;
  undefined2 local_10;
  undefined2 local_e;
  undefined2 local_c;
  int local_a;
  int local_8;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar8 = param_2;
  local_8 = LOCALLOCK();
  if (param_1 == -1) {
    param_1 = 0;
    piVar3 = (int *)*(int *)(local_8 + 0x2b);
    local_6 = (undefined2 *)(local_8 + 0x28);
    while (piVar3 != param_3) {
      param_1 = param_1 + 1;
      piVar3 = (int *)local_6[4];
      local_6 = (undefined2 *)((int)local_6 + 5);
    }
  }
  else {
    local_6 = (undefined2 *)(local_8 + 0x28 + param_1 * 5);
  }
  if ((*(byte *)(local_8 + 9) & 0x40) == 0) {
    uVar4 = (*(int *)(local_8 + 0x24) - param_1) * 5 - 5;
    puVar6 = (undefined2 *)((int)local_6 + 5);
    puVar7 = local_6;
    for (uVar5 = uVar4 >> 1; uVar5 != 0; uVar5 = uVar5 - 1) {
      puVar2 = puVar7;
      puVar7 = puVar7 + 1;
      puVar1 = puVar6;
      puVar6 = puVar6 + 1;
      *puVar2 = *puVar1;
    }
    for (uVar4 = (uint)((uVar4 & 1) != 0); uVar4 != 0; uVar4 = uVar4 - 1) {
      puVar2 = puVar7;
      puVar7 = (undefined2 *)((int)puVar7 + 1);
      puVar1 = puVar6;
      puVar6 = (undefined2 *)((int)puVar6 + 1);
      *(undefined1 *)puVar2 = *(undefined1 *)puVar1;
    }
    *(int *)(local_8 + 0x24) = *(int *)(local_8 + 0x24) + -1;
  }
  else {
    *(undefined2 *)((int)local_6 + 3) = 0;
  }
  FUN_1060_0000(&local_12,&local_e,param_3);
  FUN_1050_044a(&local_a,0,local_12,local_10,local_e,local_c,param_2);
  if ((*(byte *)(*param_3 + 9) & 0x80) != 0) {
    *(undefined2 *)(*param_3 + 10) = 0;
  }
  LOCALUNLOCK(0x1060,param_2,uVar8);
  if (local_a != 0) {
    FUN_1050_1cfc();
  }
  return;
}


