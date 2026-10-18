// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:02d2; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_0d12, FUN_1038_081e, FUN_1040_0aee, FUN_1040_09d4, FUN_10a8_0808, FUN_1040_088e]

undefined2 __stdcall16far FUN_1058_02d2(int param_1,int param_2)

{
  undefined2 uVar1;
  uint uVar2;
  
  uVar2 = (int)((uint)DAT_10f8_4d1c - param_2) >> 0xf;
  if (((int)(((uint)DAT_10f8_4d1c - param_2 ^ uVar2) - uVar2) < 2) &&
     (uVar2 = (int)((uint)DAT_10f8_4d1d - param_1) >> 0xf,
     (int)(((uint)DAT_10f8_4d1d - param_1 ^ uVar2) - uVar2) < 2)) {
    uVar1 = 1;
  }
  else {
    uVar1 = 0;
  }
  return uVar1;
}


