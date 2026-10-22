// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:0c30; signature and types are provisional.
// Calls: [USER::PTINRECT]
// Callers: [FUN_10c8_0d28, FUN_10c8_0ed2, INVENTORYWNDPROC]

int __stdcall16far FUN_10c8_0c30(undefined2 param_1,undefined2 param_2)

{
  int iVar1;
  int iVar2;
  int iVar3;
  undefined2 unaff_CS;
  
  iVar2 = 0x78e;
  iVar3 = 0;
  do {
    iVar1 = PTINRECT(unaff_CS,param_1,param_2,iVar2 + 2);
    if (iVar1 != 0) {
      return iVar3;
    }
    iVar2 = iVar2 + 10;
    iVar3 = iVar3 + 1;
    unaff_CS = 0x32f0;
  } while (iVar3 < 0xf);
  return -1;
}


