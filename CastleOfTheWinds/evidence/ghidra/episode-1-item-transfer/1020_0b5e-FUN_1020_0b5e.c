// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0b5e; signature and types are provisional.
// Calls: [USER::CHILDWINDOWFROMPOINT]
// Callers: [FUN_1020_0ed0, FUN_1020_0d26]

int __stdcall16far FUN_1020_0b5e(undefined2 param_1,undefined2 param_2)

{
  int iVar1;
  int iVar2;
  int *piVar3;
  undefined2 unaff_CS;
  
  iVar1 = CHILDWINDOWFROMPOINT(unaff_CS,param_1,param_2);
  if (((iVar1 != 0) && (DAT_10f8_4d88 != iVar1)) && (iVar2 = 0, 0 < DAT_10f8_4cbc)) {
    piVar3 = (int *)&DAT_10f8_4b60;
    do {
      if (*piVar3 == iVar1) {
        return iVar2;
      }
      piVar3 = (int *)((int)piVar3 + 0x11);
      iVar2 = iVar2 + 1;
    } while (iVar2 < DAT_10f8_4cbc);
  }
  return -1;
}


