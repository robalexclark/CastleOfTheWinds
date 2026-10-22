// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:1ca0; signature and types are provisional.
// Calls: [GDI::LINETO, GDI::SETROP2, GDI::MOVETO]
// Callers: [FUN_1000_1d16, FUN_1000_1c98, WNDPROC]

void __stdcall16far FUN_1088_1ca0(undefined2 *param_1)

{
  undefined2 uVar1;
  undefined2 unaff_CS;
  undefined2 uVar2;
  undefined2 uVar3;
  
  uVar1 = SETROP2(unaff_CS,6);
  if (DAT_10d8_009c == 0) {
    MOVETO(0x32f0,DAT_10d8_4240,*param_1);
    uVar3 = *param_1;
    uVar2 = DAT_10d8_4230;
  }
  else {
    MOVETO(0x32f0,param_1[1],0);
    uVar2 = param_1[1];
    uVar3 = DAT_10d8_422e;
  }
  LINETO(0x32f0,uVar2,uVar3);
  SETROP2(0x32f0,uVar1);
  return;
}


