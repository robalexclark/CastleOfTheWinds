// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:00bc; signature and types are provisional.
// Calls: [FUN_1010_1f96, FUN_1010_1f56, FUN_1010_03fe, FUN_1010_151c, FUN_1010_21c1, FUN_1010_1b46, FUN_1010_1368, FUN_1010_09dc]
// Callers: [FUN_1098_25c2, FUN_1098_2d26, FUN_1008_26ec, FUN_1008_260c, FUN_1098_2c68, FUN_1098_2876, FUN_1098_01fe, FUN_1098_0ba6, FUN_1018_0e2c, FUN_1008_1d4c]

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
  local_4 = 0x10d8;
  uVar3 = 0xffff;
  if ((*(byte *)(param_1 + 6) & 0x40) != 0) {
    *(undefined1 *)(param_1 + 6) = 0;
    return 0xffff;
  }
  if ((*(byte *)(param_1 + 6) & 0x83) == 0) goto LAB_1010_01a0;
  uVar3 = FUN_1010_151c(param_1);
  local_6 = *(int *)(param_1 + 0xa4);
  FUN_1010_1368(param_1);
  if (DAT_10d8_08b2 < (int)(uint)*(byte *)(param_1 + 7)) {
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
    FUN_1010_1f96(&local_10,0x882,uVar4);
    local_12 = local_e;
    if (local_10 == '\\') {
      local_12 = &uStack_f;
    }
    else {
      FUN_1010_1f56(&local_10,0x884);
    }
    FUN_1010_03fe(local_6,local_12,10);
    iVar2 = FUN_1010_09dc(0x1010,&local_10);
    if (iVar2 == 0) goto LAB_1010_01a0;
  }
  uVar3 = 0xffff;
LAB_1010_01a0:
  *(undefined1 *)(param_1 + 6) = 0;
  return uVar3;
}


