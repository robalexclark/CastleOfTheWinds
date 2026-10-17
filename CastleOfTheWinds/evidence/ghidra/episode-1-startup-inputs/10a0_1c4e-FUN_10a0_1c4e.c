// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:1c4e; signature and types are provisional.
// Calls: [GDI::SETROP2, GDI::MOVETO, GDI::LINETO]
// Callers: [FUN_1000_1d32, FUN_1000_1cb4, WNDPROC]

void __stdcall16far FUN_10a0_1c4e(undefined2 *param_1)

{
  undefined2 uVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  undefined2 uVar3;
  
  uVar1 = SETROP2(unaff_CS,6);
  if (DAT_10f8_009c == 0) {
    MOVETO(0x2cf0,DAT_10f8_413a,*param_1);
    uVar3 = *param_1;
    uVar2 = DAT_10f8_412a;
  }
  else {
    MOVETO(0x2cf0,param_1[1],0);
    uVar2 = param_1[1];
    uVar3 = DAT_10f8_4128;
  }
  LINETO(0x2cf0,uVar2,uVar3);
  SETROP2(0x2cf0,uVar1);
  return;
}


