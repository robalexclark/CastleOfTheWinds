// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:13fe; signature and types are provisional.
// Calls: [FUN_10a0_2260, FUN_10a8_15ba]
// Callers: [FUN_10a8_33d2, FUN_10a8_2ffe, FUN_10a8_34fa, FUN_10a8_0caa, FUN_10a8_313e, FUN_10a8_3266, FUN_10a8_359c, FUN_10a8_0808]

void __stdcall16far FUN_10a8_13fe(int param_1,uint *param_2,uint *param_3)

{
  uint uVar1;
  uint uVar2;
  uint uVar3;
  int iVar4;
  uint uVar5;
  int iVar6;
  int iVar7;
  int iVar8;
  int iVar9;
  int iVar10;
  uint uVar11;
  int local_a;
  uint local_8;
  
  local_8 = (uint)DAT_10f8_4d1c;
  uVar11 = (uint)DAT_10f8_4d1d;
  uVar1 = *param_3;
  uVar2 = *param_2;
  if ((local_8 != uVar1) || (uVar11 != uVar2)) {
    uVar3 = -(local_8 - uVar1);
    if ((int)uVar3 < 1) {
      iVar4 = -1;
    }
    else {
      iVar4 = 1;
    }
    uVar5 = uVar2 - uVar11;
    if ((int)uVar5 < 1) {
      iVar6 = -1;
    }
    else {
      iVar6 = 1;
    }
    iVar7 = (uVar3 ^ (int)uVar3 >> 0xf) - ((int)uVar3 >> 0xf);
    iVar8 = (uVar5 ^ (int)uVar5 >> 0xf) - ((int)uVar5 >> 0xf);
    if (iVar7 < iVar8) {
      iVar9 = iVar7 * 2 - iVar8;
      iVar8 = iVar9 - iVar8;
      uVar11 = uVar11 + iVar6;
      if (uVar11 != uVar2) {
        local_a = local_8 << 6;
        do {
          iVar10 = iVar7 * 2;
          if (-1 < iVar9) {
            local_a = local_a + iVar4 * 0x40;
            local_8 = local_8 + iVar4;
            iVar10 = iVar8;
          }
          iVar9 = iVar9 + iVar10;
          iVar10 = FUN_10a0_2260(*(undefined1 *)((local_a + uVar11) * 3 + 0xce2));
          if ((iVar10 != 0) ||
             ((param_1 != 0 && (iVar10 = FUN_10a8_15ba(uVar11,local_8), iVar10 != 0))))
          goto LAB_10a8_15a0;
          uVar11 = uVar11 + iVar6;
        } while (uVar11 != uVar2);
      }
    }
    else {
      iVar9 = iVar8 * 2 - iVar7;
      iVar7 = iVar9 - iVar7;
      local_8 = local_8 + iVar4;
      if (local_8 != uVar1) {
        local_a = local_8 * 0x40;
        do {
          iVar10 = iVar8 * 2;
          if (-1 < iVar9) {
            uVar11 = uVar11 + iVar6;
            iVar10 = iVar7;
          }
          iVar9 = iVar9 + iVar10;
          iVar10 = FUN_10a0_2260(*(undefined1 *)((local_a + uVar11) * 3 + 0xce2));
          if ((iVar10 != 0) ||
             ((param_1 != 0 && (iVar10 = FUN_10a8_15ba(uVar11,local_8), iVar10 != 0)))) {
LAB_10a8_15a0:
            *param_3 = local_8;
            *param_2 = uVar11;
            return;
          }
          local_a = local_a + iVar4 * 0x40;
          local_8 = local_8 + iVar4;
        } while (local_8 != uVar1);
      }
    }
  }
  return;
}


