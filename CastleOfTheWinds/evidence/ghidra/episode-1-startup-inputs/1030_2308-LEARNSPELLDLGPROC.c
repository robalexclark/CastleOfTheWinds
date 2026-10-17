// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1030:2308; signature and types are provisional.
// Calls: [USER::SENDDLGITEMMESSAGE, FUN_10a8_066c, FUN_10a8_0000, USER::ENDDIALOG, FUN_1000_1dbe]
// Callers: []

undefined2 __stdcall16far
LEARNSPELLDLGPROC(undefined2 param_1,undefined2 param_2,int param_3,int param_4,undefined2 param_5)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  undefined2 unaff_CS;
  
  if (param_4 == 0x110) {
    FUN_10a8_066c(param_5);
  }
  else {
    if (param_4 != 0x111) {
      return 0;
    }
    if (param_3 == 1) {
      iVar1 = SENDDLGITEMMESSAGE(unaff_CS,0,0,0,0x409,0xae);
      ENDDIALOG(0x2cf0,0);
      iVar3 = 0x63a;
      iVar2 = 0;
      do {
        iVar4 = iVar1;
        if ((*(char *)(iVar3 + 4) == -1) && (iVar4 = iVar1 + -1, iVar1 == 0)) break;
        iVar3 = iVar3 + 0xc;
        iVar2 = iVar2 + 1;
        iVar1 = iVar4;
      } while (iVar2 < 0x24);
      FUN_10a8_0000(iVar2);
    }
    else {
      if (param_3 != 0x419) {
        return 0;
      }
      FUN_1000_1dbe(0x103,0,1);
    }
  }
  return 1;
}


