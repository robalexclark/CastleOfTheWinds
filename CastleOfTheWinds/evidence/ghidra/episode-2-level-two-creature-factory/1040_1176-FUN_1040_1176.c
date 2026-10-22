// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1176; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_1626, FUN_1078_2d50, FUN_1090_0808, FUN_1078_2518, FUN_1028_0c16, FUN_1078_3074, FUN_1078_34b2, FUN_1078_1142, FUN_1078_1b8e, FUN_1090_1036, FUN_1090_2006, FUN_1078_278c, FUN_1020_1000, FUN_1078_1964, FUN_1078_2a66, FUN_1090_122c, FUN_1078_1d60, FUN_1078_2206, FUN_1078_15b0, FUN_1078_200e]

int __stdcall16far FUN_1040_1176(int param_1,int param_2,int param_3,int param_4)

{
  int iVar1;
  int iVar2;
  uint uVar3;
  
  uVar3 = param_2 - param_4 >> 0xf;
  iVar1 = (param_2 - param_4 ^ uVar3) - uVar3;
  uVar3 = param_1 - param_3 >> 0xf;
  iVar2 = (param_1 - param_3 ^ uVar3) - uVar3;
  if (iVar2 < iVar1) {
    iVar2 = iVar1;
  }
  return iVar2;
}


