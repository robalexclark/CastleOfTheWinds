// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:1a1c; signature and types are provisional.
// Calls: [FUN_1050_0066, FUN_1040_1faa, FUN_1040_1f56, FUN_1098_1b82, FUN_1010_01fa, FUN_1098_1ca0, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK]
// Callers: [FUN_1098_1b82, FUN_1098_0ba6, FUN_1098_2876]

undefined2 __stdcall16far FUN_1098_1a1c(undefined2 param_1,undefined2 param_2)

{
  undefined2 *puVar1;
  undefined2 *puVar2;
  undefined2 *puVar3;
  undefined2 *puVar4;
  undefined2 uVar5;
  undefined2 *puVar6;
  undefined2 *puVar7;
  int iVar8;
  undefined2 *puVar9;
  undefined2 *puVar10;
  int unaff_BP;
  undefined2 *puVar11;
  undefined2 uVar12;
  undefined2 local_3a [18];
  uint local_16;
  uint local_14;
  undefined2 *local_c;
  undefined2 local_a;
  undefined2 *local_8;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar8 = FUN_1010_01fa(local_3a,0x2d,1,param_2);
  if (iVar8 != 1) {
    return 0;
  }
  iVar8 = 0x2d;
  local_14 = local_16;
  if (1 < local_16) {
    iVar8 = (local_16 + 8) * 5;
  }
  local_a = FUN_1040_1f56(iVar8,0x42);
  uVar12 = 0x32f0;
  local_c = (undefined2 *)LOCALLOCK(0x1040,local_a);
  puVar10 = local_3a;
  puVar11 = local_c;
  for (iVar8 = 0x16; iVar8 != 0; iVar8 = iVar8 + -1) {
    puVar2 = puVar11;
    puVar11 = puVar11 + 1;
    puVar1 = puVar10;
    puVar10 = puVar10 + 1;
    *puVar2 = *puVar1;
  }
  *(undefined1 *)puVar11 = *(undefined1 *)puVar10;
  if (1 < local_16) {
    uVar12 = 0x1010;
    iVar8 = FUN_1010_01fa((undefined1 *)((int)local_c + 0x2d),5,local_16 - 1,param_2);
    if (iVar8 - local_16 != -1) goto LAB_1098_1b5b;
  }
  local_c[5] = param_1;
  if (local_c[3] != 0) {
    iVar8 = FUN_1098_1ca0(param_2);
    local_c[3] = iVar8;
    if (iVar8 == 0) {
LAB_1098_1b5b:
      LOCALUNLOCK(uVar12,local_a);
      FUN_1040_1faa(local_a);
      return 0;
    }
  }
  uVar5 = local_a;
  puVar10 = (undefined2 *)((int)local_c + local_c[0x12] * 5 + 0x28);
  puVar11 = local_c + 0x14;
  if (puVar11 < puVar10) {
    do {
      local_8 = puVar10;
      if (*(int *)((int)puVar11 + 3) != 0) {
        iVar8 = FUN_1098_1b82(uVar5,param_2);
        puVar10 = local_c;
        *(int *)((int)puVar11 + 3) = iVar8;
        if (iVar8 == 0) {
          puVar9 = local_c + 0x14;
          puVar6 = puVar9;
          puVar7 = puVar11;
          puVar3 = local_8;
          puVar4 = local_6;
          while (local_8 = puVar7, local_6 = puVar6, puVar9 < puVar11) {
            puVar6 = local_6;
            puVar7 = local_8;
            puVar3 = local_8;
            puVar4 = local_6;
            if (*(int *)((int)puVar10 + 0x2b) != 0) {
              uVar12 = 0x1050;
              FUN_1050_0066(*(undefined2 *)((int)puVar10 + 0x2b));
              puVar6 = local_6;
              puVar7 = local_8;
              puVar3 = local_8;
              puVar4 = local_6;
            }
          }
          local_8 = puVar3;
          local_6 = puVar4;
          if (local_c[3] != 0) {
            uVar12 = 0x1040;
            FUN_1040_1faa(local_c[3]);
          }
          goto LAB_1098_1b5b;
        }
      }
      puVar11 = (undefined2 *)((int)puVar11 + 5);
      puVar10 = local_8;
    } while (puVar11 < local_8);
  }
  LOCALUNLOCK(uVar12,uVar5);
  return uVar5;
}


