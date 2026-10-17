// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1060:5344; signature and types are provisional.
// Calls: [FUN_1058_1f58, FUN_1060_0000]
// Callers: [FUN_1088_0704]

undefined2 * __stdcall16far FUN_1060_5344(undefined2 param_1)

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
  uStack_4 = 0x10f8;
  uVar7 = 0x42;
  uVar3 = FUN_1060_0000(local_86,param_1);
  local_6 = (undefined2 *)FUN_1058_1f58(uVar3,uVar7);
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


