// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:00bc; signature and types are provisional.
// Calls: [FUN_1010_09dc, FUN_1010_21c1, FUN_1010_1f56, FUN_1010_1b46, FUN_1010_03fe, FUN_1010_1f96, FUN_1010_1368, FUN_1010_151c]
// Callers: [FUN_1030_0e16, FUN_10b0_24c2, FUN_1008_1d4c, FUN_10b0_0ba6, FUN_10b0_2776, FUN_10b0_01fe, FUN_10b0_2b68, FUN_1008_260c, FUN_10b0_2c26, FUN_1008_26ec]

undefined2 __cdecl16far FUN_1010_00bc(int param_1)

{
  bool bVar1;
  int iVar2;
  int unaff_BP;
  undefined2 uVar3;
  uint uVar4;
  undefined1 *local_12;
  char local_10;
  undefined1 uStack_f;
  undefined1 local_e [8];
  int local_6;
  undefined2 local_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  local_4 = 0x10f8;
  uVar3 = 0xffff;
  if ((*(byte *)(param_1 + 6) & 0x40) != 0) {
    *(undefined1 *)(param_1 + 6) = 0;
    return 0xffff;
  }
  if ((*(byte *)(param_1 + 6) & 0x83) == 0) goto LAB_1010_01a0;
  uVar3 = FUN_1010_151c(param_1);
  local_6 = *(int *)(param_1 + 0xa4);
  FUN_1010_1368(param_1);
  if (DAT_10f8_08a6 < (int)(uint)*(byte *)(param_1 + 7)) {
    uVar4 = 0;
    iVar2 = FUN_1010_21c1();
    if (iVar2 < 0) goto LAB_1010_0124;
LAB_1010_013c:
    bVar1 = false;
  }
  else {
    uVar4 = (uint)*(byte *)(param_1 + 7);
    iVar2 = FUN_1010_1b46();
    if (-1 < iVar2) goto LAB_1010_013c;
LAB_1010_0124:
    bVar1 = true;
  }
  if (!bVar1) {
    if (local_6 == 0) goto LAB_1010_01a0;
    FUN_1010_1f96(&local_10,0x876,uVar4);
    local_12 = local_e;
    if (local_10 == '\\') {
      local_12 = &uStack_f;
    }
    else {
      FUN_1010_1f56(&local_10,0x878);
    }
    FUN_1010_03fe(local_6,local_12,10);
    iVar2 = FUN_1010_09dc();
    if (iVar2 == 0) goto LAB_1010_01a0;
  }
  uVar3 = 0xffff;
LAB_1010_01a0:
  *(undefined1 *)(param_1 + 6) = 0;
  return uVar3;
}


