// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:0522; signature and types are provisional.
// Calls: [FUN_1010_151c, FUN_1010_1b7e, FUN_1010_05a4]
// Callers: [FUN_1098_1b82, FUN_1008_260c, FUN_1018_0e2c, FUN_1098_0ba6, FUN_1098_01fe]

undefined2 __cdecl16far FUN_1010_0522(int param_1,uint param_2,int param_3,int param_4)

{
  uint uVar1;
  int in_DX;
  undefined2 unaff_CS;
  bool bVar2;
  long lVar3;
  
  if ((((*(byte *)(param_1 + 6) & 0x83) == 0) || (2 < param_4)) || (param_4 < 0)) {
    DAT_10d8_08a2 = 0x16;
  }
  else {
    *(byte *)(param_1 + 6) = *(byte *)(param_1 + 6) & 0xef;
    if (param_4 == 1) {
      unaff_CS = 0x1010;
      uVar1 = FUN_1010_05a4(param_1);
      bVar2 = CARRY2(param_2,uVar1);
      param_2 = param_2 + uVar1;
      param_3 = param_3 + in_DX + (uint)bVar2;
      param_4 = 0;
    }
    FUN_1010_151c(param_1);
    if ((*(byte *)(param_1 + 6) & 0x80) != 0) {
      *(byte *)(param_1 + 6) = *(byte *)(param_1 + 6) & 0xfc;
    }
    lVar3 = FUN_1010_1b7e(unaff_CS,*(undefined1 *)(param_1 + 7),param_2,param_3,param_4);
    if (lVar3 != -1) {
      return 0;
    }
  }
  return 0xffff;
}


