// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1048:55b2; signature and types are provisional.
// Calls: [FUN_1048_0000, FUN_1040_1f56]
// Callers: [FUN_1070_07bc]

undefined2 * __stdcall16far FUN_1048_55b2(undefined2 param_1)

{
  undefined2 *puVar1;
  undefined2 *puVar2;
  uint uVar3;
  uint uVar4;
  int unaff_BP;
  undefined2 *puVar5;
  undefined2 *puVar6;
  undefined2 uVar7;
  undefined2 local_86 [64];
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar7 = 0x42;
  uVar3 = FUN_1048_0000(local_86,param_1);
  local_6 = (undefined2 *)FUN_1040_1f56(uVar3,uVar7);
  if (local_6 == (undefined2 *)0x0) {
    local_6 = (undefined2 *)0x0;
  }
  else {
    puVar6 = (undefined2 *)*local_6;
    puVar5 = local_86;
    for (uVar4 = uVar3 >> 1; uVar4 != 0; uVar4 = uVar4 - 1) {
      puVar2 = puVar6;
      puVar6 = puVar6 + 1;
      puVar1 = puVar5;
      puVar5 = puVar5 + 1;
      *puVar2 = *puVar1;
    }
    for (uVar3 = (uint)((uVar3 & 1) != 0); uVar3 != 0; uVar3 = uVar3 - 1) {
      puVar2 = puVar6;
      puVar6 = (undefined2 *)((int)puVar6 + 1);
      puVar1 = puVar5;
      puVar5 = (undefined2 *)((int)puVar5 + 1);
      *(undefined1 *)puVar2 = *(undefined1 *)puVar1;
    }
  }
  return local_6;
}


