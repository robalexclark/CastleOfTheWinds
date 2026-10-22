// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:25f8; signature and types are provisional.
// Calls: [KERNEL::LOCALALLOC, KERNEL::LOCKSEGMENT, KERNEL::UNLOCKSEGMENT]
// Callers: [FUN_1010_0724, FUN_1010_22c4, FUN_1010_2296]

int __cdecl16far FUN_1010_25f8(int param_1)

{
  int iVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  
  if (param_1 == 0) {
    param_1 = 1;
  }
  while( true ) {
    LOCKSEGMENT(unaff_CS,0xffff);
    uVar2 = 0x20;
    iVar1 = LOCALALLOC(0x2cf0,param_1);
    unaff_CS = 0x2cf0;
    UNLOCKSEGMENT(0x2cf0,0xffff,uVar2);
    if (iVar1 != 0) {
      return iVar1;
    }
    if (DAT_10f8_0970 == 0 && DAT_10f8_096e == (code *)0x0) break;
    iVar1 = (*DAT_10f8_096e)(0x2cf0,param_1);
    if (iVar1 == 0) {
      return 0;
    }
  }
  return 0;
}


