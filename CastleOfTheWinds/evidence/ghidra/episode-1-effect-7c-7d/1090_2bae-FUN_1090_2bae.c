// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2bae; signature and types are provisional.
// Calls: []
// Callers: [FUN_1090_2044, FUN_1090_1e62, FUN_1090_18fe]

undefined1 __stdcall16far FUN_1090_2bae(int param_1,int param_2,int param_3,int param_4)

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
  return *(undefined1 *)(iVar2 * 7 + iVar1 + 0x627);
}


