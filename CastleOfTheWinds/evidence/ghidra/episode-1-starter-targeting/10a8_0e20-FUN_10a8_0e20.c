// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:0e20; signature and types are provisional.
// Calls: [FUN_1048_0298, USER::SETCURSOR, FUN_10a8_2f12]
// Callers: [FUN_10a8_0332]

void __stdcall16far FUN_10a8_0e20(int param_1,int param_2)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  
  iVar1 = param_2 + -5;
  if (iVar1 < 0) {
    iVar1 = 0;
  }
  iVar2 = param_1 + -5;
  if (iVar2 < 0) {
    iVar2 = 0;
  }
  iVar3 = param_2 + 5;
  if (DAT_10f8_0480 < param_2 + 5) {
    iVar3 = DAT_10f8_0480;
  }
  iVar4 = param_1 + 5;
  if (DAT_10f8_0482 < param_1 + 5) {
    iVar4 = DAT_10f8_0482;
  }
  FUN_10a8_2f12(7,iVar4,iVar3,iVar2,iVar1);
  DAT_10f8_4eac = DAT_10f8_3d72;
  SETCURSOR();
  FUN_1048_0298(0,0x39c);
  return;
}


