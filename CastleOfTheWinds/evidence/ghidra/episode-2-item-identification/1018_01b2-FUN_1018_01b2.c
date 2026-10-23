// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1018:01b2; signature and types are provisional.
// Calls: [USER::GETACTIVEWINDOW, KERNEL::MAKEPROCINSTANCE, KERNEL::FREEPROCINSTANCE, USER::DIALOGBOX]
// Callers: [FUN_1090_1308, FUN_1090_136c]

undefined2 __stdcall16far FUN_1018_01b2(undefined2 param_1)

{
  undefined2 unaff_CS;
  long lVar1;
  undefined2 uVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  
  DAT_10d8_3d76 = param_1;
  uVar4 = 0x1018;
  lVar1 = MAKEPROCINSTANCE(unaff_CS,DAT_10d8_3d38,0x226);
  if (lVar1 == 0) {
    uVar4 = 0;
  }
  else {
    uVar3 = 0x131;
    uVar2 = 0x32f0;
    uVar4 = GETACTIVEWINDOW(0x32f0,0x131,0,DAT_10d8_3d38,uVar4);
    uVar4 = DIALOGBOX(0x32f0,lVar1,uVar4,uVar2,uVar3);
    FREEPROCINSTANCE(0x32f0,(int)lVar1);
    DAT_10d8_3d76 = 0;
  }
  return uVar4;
}


