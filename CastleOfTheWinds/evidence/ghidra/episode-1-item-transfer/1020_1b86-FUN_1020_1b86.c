// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:1b86; signature and types are provisional.
// Calls: [FUN_1060_4d72, USER::SETWINDOWTEXT, FUN_1058_16b6, FUN_1058_16e4, FUN_1060_4db6]
// Callers: [FUN_1020_1b56, FUN_1020_0ed0, FUN_1000_23b4]

void __cdecl16far FUN_1020_1b86(void)

{
  uint uVar1;
  uint uVar2;
  int in_DX;
  int iVar3;
  int unaff_BP;
  undefined2 uVar4;
  undefined1 local_208 [256];
  undefined1 local_108 [256];
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  uVar1 = FUN_1058_16b6();
  iVar3 = in_DX;
  uVar2 = FUN_1058_16e4();
  local_8 = uVar1 + uVar2;
  local_6 = in_DX + iVar3 + (uint)CARRY2(uVar1,uVar2);
  iVar3 = *DAT_10f8_4dea;
  if (DAT_10f8_05ae == -1) {
    uVar4 = 0xe2;
  }
  else {
    uVar4 = *(undefined2 *)*(undefined2 *)(DAT_10f8_05ae * 0xe + 0x52c);
  }
  FUN_1060_4d72(300,local_6,local_8,uVar4,0xb8,5,local_108);
  FUN_1060_4db6(300,*(undefined2 *)(iVar3 + 0x16),*(undefined2 *)(iVar3 + 0x14),
                *(undefined2 *)(iVar3 + 0xe),*(undefined2 *)(iVar3 + 0xc),local_108,local_208);
  FUN_1060_4db6(0,*(undefined2 *)(iVar3 + 0x1a),*(undefined2 *)(iVar3 + 0x18),
                *(undefined2 *)(iVar3 + 0x12),*(undefined2 *)(iVar3 + 0x10),local_208,local_108);
  SETWINDOWTEXT(0x1060,local_108);
  return;
}


