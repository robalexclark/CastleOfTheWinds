// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:13fe; signature and types are provisional.
// Calls: [FUN_1088_22e0, FUN_1090_15ba]
// Callers: [FUN_1090_0808, FUN_1090_2ffe, FUN_1090_34b8, FUN_1090_311a, FUN_1090_3242, FUN_1090_3390, FUN_1090_0caa, FUN_1090_355a]

void __stdcall16far FUN_1090_13fe(int param_1,uint *param_2,uint *param_3)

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
  
  local_8 = (uint)DAT_10d8_4e22;
  uVar11 = (uint)DAT_10d8_4e23;
  uVar1 = *param_3;
  uVar2 = *param_2;
  if ((local_8 != uVar1) || (uVar2 != uVar11)) {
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
          iVar10 = FUN_1088_22e0(*(undefined1 *)((local_a + uVar11) * 3 + 0xcf2));
          if ((iVar10 != 0) ||
             ((param_1 != 0 && (iVar10 = FUN_1090_15ba(uVar11,local_8), iVar10 != 0))))
          goto LAB_1090_15a0;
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
          iVar10 = FUN_1088_22e0(*(undefined1 *)((local_a + uVar11) * 3 + 0xcf2));
          if ((iVar10 != 0) ||
             ((param_1 != 0 && (iVar10 = FUN_1090_15ba(uVar11,local_8), iVar10 != 0)))) {
LAB_1090_15a0:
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


