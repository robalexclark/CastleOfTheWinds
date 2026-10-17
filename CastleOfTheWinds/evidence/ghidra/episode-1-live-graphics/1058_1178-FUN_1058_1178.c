// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1178; signature and types are provisional.
// Calls: []
// Callers: [FUN_10a8_1036, FUN_1040_0bf2, FUN_1090_0b9a, FUN_10a8_0808, FUN_1090_0d76, FUN_10a8_122c, FUN_1090_0874, FUN_1090_0f48, FUN_10a8_2006, FUN_1090_1140, FUN_1058_1628, FUN_1038_1000]

int __stdcall16far FUN_1058_1178(int param_1,int param_2,int param_3,int param_4)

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


