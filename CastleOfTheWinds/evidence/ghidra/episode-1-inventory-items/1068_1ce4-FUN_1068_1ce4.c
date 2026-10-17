// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:1ce4; signature and types are provisional.
// Calls: [FUN_1010_0bb8, FUN_1048_057e, FUN_1010_0b0a]
// Callers: [FUN_1068_06d4, NUMBERDLGPROC, FUN_1008_3168, FUN_1088_02b4, FUN_1068_179a, FUN_1080_175e, FUN_1068_0162]

void __cdecl16far FUN_1068_1ce4(void)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  undefined4 uVar4;
  uint uVar5;
  uint uVar6;
  
  if (DAT_10f8_4dea != (int *)0x0) {
    iVar3 = *DAT_10f8_4dea;
    uVar1 = *(uint *)(iVar3 + 0xc);
    uVar2 = *(uint *)(iVar3 + 0xe);
    uVar5 = *(uint *)(iVar3 + 0x14);
    uVar6 = *(uint *)(iVar3 + 0x16);
    if ((uVar6 >> 1 < uVar2) ||
       ((uVar6 >> 1 <= uVar2 && ((uint)(CONCAT12((uVar6 & 1) != 0,uVar5) >> 1) <= uVar1)))) {
      uVar4 = FUN_1010_0b0a(uVar1 * 2 - (uVar5 & 0xfffe),
                            ((uVar2 << 1 | (uint)((int)uVar1 < 0)) - uVar6) -
                            (uint)(uVar1 * 2 < (uVar5 & 0xfffe)),0x32,0);
      iVar3 = FUN_1010_0bb8(uVar4,uVar5,uVar6);
      DAT_10f8_4d18 = iVar3 + 0x32;
    }
    else {
      DAT_10f8_4d18 = 0x32;
    }
    FUN_1048_057e(2);
  }
  return;
}


