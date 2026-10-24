// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:1afa; signature and types are provisional.
// Calls: []
// Callers: [FUN_1070_0c64, FUN_1090_0808, FUN_1028_0000, FUN_1020_0af6, FUN_1040_1db8, FUN_1070_21e2, FUN_1028_0d36, FUN_1020_0e2e, FUN_1078_3abe, FUN_10c8_0ed2]

undefined2 __stdcall16far FUN_1070_1afa(int *param_1)

{
  undefined2 uVar1;
  
  if ((((*param_1 == 0) && ((*(byte *)((int)param_1 + 5) & 0xfc) == 0)) &&
      ((*(byte *)(param_1 + 2) & 0x7f) == 0)) &&
     ((param_1[3] == 0 && ((param_1[1] == 0 || (*(int *)(*(int *)param_1[1] + 0x24) == 0)))))) {
    uVar1 = 1;
  }
  else {
    uVar1 = 0;
  }
  return uVar1;
}


