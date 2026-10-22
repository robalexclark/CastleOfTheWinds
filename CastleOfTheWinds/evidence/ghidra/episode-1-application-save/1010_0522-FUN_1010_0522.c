// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:0522; signature and types are provisional.
// Calls: [FUN_1010_05a4, FUN_1010_151c, FUN_1010_1b7e]
// Callers: [FUN_1008_260c, FUN_10b0_0ba6, FUN_1030_0e16, FUN_10b0_01fe, FUN_10b0_1a82]

undefined2 __cdecl16far FUN_1010_0522(int param_1,undefined2 param_2,undefined2 param_3,int param_4)

{
  long lVar1;
  
  if ((((*(byte *)(param_1 + 6) & 0x83) == 0) || (2 < param_4)) || (param_4 < 0)) {
    DAT_10f8_0896 = 0x16;
  }
  else {
    *(byte *)(param_1 + 6) = *(byte *)(param_1 + 6) & 0xef;
    if (param_4 == 1) {
      FUN_1010_05a4(param_1);
    }
    FUN_1010_151c(param_1);
    if ((*(byte *)(param_1 + 6) & 0x80) != 0) {
      *(byte *)(param_1 + 6) = *(byte *)(param_1 + 6) & 0xfc;
    }
    lVar1 = FUN_1010_1b7e();
    if (lVar1 != -1) {
      return 0;
    }
  }
  return 0xffff;
}


