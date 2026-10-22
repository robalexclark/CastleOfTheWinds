// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:1162; signature and types are provisional.
// Calls: []
// Callers: [FUN_1070_05cc, FUN_1070_07bc, FUN_1020_081e, FUN_1070_0baa, FUN_1028_0d36, FUN_1070_02e4, FUN_1070_2914]

undefined2 __stdcall16far FUN_1028_1162(int param_1,int param_2)

{
  int iVar1;
  int iVar2;
  
  if ((int)(param_2 - (uint)DAT_10d8_4e22) < 1) {
    if ((int)(param_2 - (uint)DAT_10d8_4e22) < 0) {
      iVar1 = 0;
    }
    else {
      iVar1 = 1;
    }
  }
  else {
    iVar1 = 2;
  }
  if ((int)-((uint)DAT_10d8_4e23 - param_1) < 1) {
    if ((int)-((uint)DAT_10d8_4e23 - param_1) < 0) {
      iVar2 = 0;
    }
    else {
      iVar2 = 1;
    }
  }
  else {
    iVar2 = 2;
  }
  return *(undefined2 *)((iVar1 * 3 + iVar2) * 2 + 0x262);
}


