// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3672; signature and types are provisional.
// Calls: [FUN_1040_113e, FUN_1078_3cda, FUN_1040_11ac, FUN_1078_3abe, FUN_1040_031a]
// Callers: [FUN_1078_1964, FUN_1078_1142]

void __stdcall16far FUN_1078_3672(int param_1)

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
  uStack_4 = 0x10d8;
  local_6 = (uint)*(byte *)(param_1 + 0x16);
  local_8 = (uint)*(byte *)(param_1 + 0x17);
  iVar4 = 0;
  do {
    puVar7 = &local_a;
    puVar6 = &local_c;
    uVar5 = local_8;
    uVar3 = local_6;
    iVar2 = FUN_1040_031a(8);
    FUN_1040_11ac(iVar2 + 1,uVar5,uVar3,puVar6,puVar7);
    iVar2 = FUN_1078_3cda(3,local_c,local_a,param_1);
    if (iVar2 != 0) break;
    iVar4 = iVar4 + 1;
  } while (iVar4 < 3);
  if (iVar4 == 3) {
    uVar3 = FUN_1040_113e(param_1,0x32);
    puVar1 = (uint *)(param_1 + 0xe);
    uVar5 = *puVar1;
    *puVar1 = *puVar1 + uVar3;
    *(int *)(param_1 + 0x10) = *(int *)(param_1 + 0x10) + (uint)CARRY2(uVar5,uVar3);
  }
  else {
    FUN_1078_3abe(local_c,local_a,param_1);
  }
  return;
}


