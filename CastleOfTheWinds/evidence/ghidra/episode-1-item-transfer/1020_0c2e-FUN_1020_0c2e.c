// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0c2e; signature and types are provisional.
// Calls: [USER::PTINRECT]
// Callers: [FUN_1020_0ed0, INVENTORYWNDPROC, FUN_1020_0d26]

int __stdcall16far FUN_1020_0c2e(undefined2 param_1,undefined2 param_2)

{
  int iVar1;
  int iVar2;
  int iVar3;
  undefined2 unaff_CS;
  
  iVar2 = 0x1d2;
  iVar3 = 0;
  do {
    iVar1 = PTINRECT(unaff_CS,param_1,param_2,iVar2 + 2);
    if (iVar1 != 0) {
      return iVar3;
    }
    iVar2 = iVar2 + 10;
    iVar3 = iVar3 + 1;
    unaff_CS = 0x2cf0;
  } while (iVar3 < 0xf);
  return -1;
}


