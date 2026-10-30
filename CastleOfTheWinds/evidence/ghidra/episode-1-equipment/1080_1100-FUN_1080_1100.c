// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:1100; signature and types are provisional.
// Calls: [FUN_1010_0932]
// Callers: [FUN_1080_070a]

void __stdcall16far FUN_1080_1100(int param_1)

{
  int iVar1;
  int *piVar2;
  
  piVar2 = (int *)&DAT_10f8_4d70;
  iVar1 = DAT_10f8_4d70;
  while (iVar1 != param_1) {
    piVar2 = piVar2 + 3;
    iVar1 = *piVar2;
  }
  FUN_1010_0932(piVar2,piVar2 + 3,(((int)(undefined2 *)&DAT_10f8_4d70 - (int)piVar2) / 6 + 3) * 6);
  DAT_10f8_4d26 = DAT_10f8_4d26 + -1;
  return;
}


