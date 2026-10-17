// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:12ea; signature and types are provisional.
// Calls: [USER::LOADICON]
// Callers: [FUN_10a0_1282]

void __stdcall16far FUN_10a0_12ea(int param_1,int param_2)

{
  undefined1 uVar1;
  undefined2 unaff_CS;
  
  if (param_2 == 0xb) {
    uVar1 = *(undefined1 *)(param_1 + 0x5f2);
  }
  else {
    uVar1 = *(undefined1 *)(param_2 + 0x5b6);
  }
  LOADICON(unaff_CS,uVar1,0);
  return;
}


