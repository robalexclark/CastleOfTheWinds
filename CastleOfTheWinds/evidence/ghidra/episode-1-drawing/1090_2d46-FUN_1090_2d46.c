// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2d46; signature and types are provisional.
// Calls: [FUN_1090_2c0c]
// Callers: [FUN_10a0_08c4]

undefined2 __stdcall16far FUN_1090_2d46(int param_1)

{
  int iVar1;
  undefined2 uVar2;
  
  iVar1 = FUN_1090_2c0c(0,0x8000,param_1);
  if ((iVar1 == 0) && ((*(byte *)(param_1 + 10) & 1) != 0)) {
    if (*(char *)(param_1 + 0x15) == -1) {
      if (*(byte *)(param_1 + 0x17) < DAT_10f8_4d1d) goto LAB_1090_2d8a;
    }
    else if (*(byte *)(param_1 + 0x15) < 4) {
      return 0;
    }
    uVar2 = 1;
  }
  else {
LAB_1090_2d8a:
    uVar2 = 0;
  }
  return uVar2;
}


