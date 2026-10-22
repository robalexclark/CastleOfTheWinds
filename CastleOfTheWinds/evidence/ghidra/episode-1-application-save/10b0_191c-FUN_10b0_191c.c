// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:191c; signature and types are provisional.
// Calls: [FUN_1058_1f58, FUN_1068_0066, FUN_1058_1fac, KERNEL::LOCALUNLOCK, FUN_1010_01fa, KERNEL::LOCALLOCK, FUN_10b0_1ba0, FUN_10b0_1a82]
// Callers: [FUN_10b0_2776, FUN_10b0_0ba6, FUN_10b0_1a82]

undefined2 __stdcall16far FUN_10b0_191c(undefined2 param_1,undefined2 param_2)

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
  uStack_4 = 0x10f8;
  iVar8 = FUN_1010_01fa(local_3a,0x2d,1,param_2);
  if (iVar8 != 1) {
    return 0;
  }
  iVar8 = 0x2d;
  local_14 = local_16;
  if (1 < local_16) {
    iVar8 = (local_16 + 8) * 5;
  }
  local_a = FUN_1058_1f58(iVar8,0x42);
  uVar12 = 0x2cf0;
  local_c = (undefined2 *)LOCALLOCK(0x1058,local_a);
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
    if (iVar8 - local_16 != -1) goto LAB_10b0_1a5b;
  }
  local_c[5] = param_1;
  if (local_c[3] != 0) {
    iVar8 = FUN_10b0_1ba0(param_2);
    local_c[3] = iVar8;
    if (iVar8 == 0) {
LAB_10b0_1a5b:
      LOCALUNLOCK(uVar12,local_a);
      FUN_1058_1fac(local_a);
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
        iVar8 = FUN_10b0_1a82(uVar5,param_2);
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
              uVar12 = 0x1068;
              FUN_1068_0066(*(undefined2 *)((int)puVar10 + 0x2b));
              puVar6 = local_6;
              puVar7 = local_8;
              puVar3 = local_8;
              puVar4 = local_6;
            }
          }
          local_8 = puVar3;
          local_6 = puVar4;
          if (local_c[3] != 0) {
            uVar12 = 0x1058;
            FUN_1058_1fac(local_c[3]);
          }
          goto LAB_10b0_1a5b;
        }
      }
      puVar11 = (undefined2 *)((int)puVar11 + 5);
      puVar10 = local_8;
    } while (puVar11 < local_8);
  }
  LOCALUNLOCK(uVar12,uVar5);
  return uVar5;
}


