// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:5078; signature and types are provisional.
// Calls: []
// Callers: [FUN_1078_15b0, FUN_1078_4c26, FUN_1078_4022, FUN_1078_3abe, FUN_1078_4204]

undefined1 __stdcall16far FUN_1078_5078(int param_1,int param_2,int param_3,int param_4)

{
  int iVar1;
  int iVar2;
  
  iVar1 = (param_1 - param_3) + 3;
  iVar2 = (param_2 - param_4) + 3;
  if (iVar2 < 7) {
    if (iVar2 < 0) {
      iVar2 = 0;
    }
  }
  else {
    iVar2 = 6;
  }
  if (iVar1 < 7) {
    if (iVar1 < 0) {
      iVar1 = 0;
    }
  }
  else {
    iVar1 = 6;
  }
  return *(undefined1 *)(iVar2 * 7 + iVar1 + 0xaa7);
}


