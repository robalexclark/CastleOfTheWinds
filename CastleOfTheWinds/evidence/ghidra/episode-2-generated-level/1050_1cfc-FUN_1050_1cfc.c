// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1cfc; signature and types are provisional.
// Calls: [FUN_1030_0546, FUN_1010_0b0a, FUN_1010_0bb8]
// Callers: [NUMBERDLGPROC, FUN_1050_06d2, FUN_1050_0162, FUN_1008_3168, FUN_1050_17b0, FUN_1068_1664, FUN_1070_02e4]

void __cdecl16far FUN_1050_1cfc(void)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  undefined4 uVar4;
  uint uVar5;
  uint uVar6;
  
  if (DAT_10d8_4ef0 != (int *)0x0) {
    iVar3 = *DAT_10d8_4ef0;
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
      DAT_10d8_4e1e = iVar3 + 0x32;
    }
    else {
      DAT_10d8_4e1e = 0x32;
    }
    FUN_1030_0546(2);
  }
  return;
}


