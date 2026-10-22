// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1018:1bba; signature and types are provisional.
// Calls: [KERNEL::FREEPROCINSTANCE, USER::DIALOGBOX, USER::GETACTIVEWINDOW, KERNEL::MAKEPROCINSTANCE]
// Callers: [WNDPROC]

void __cdecl16far FUN_1018_1bba(void)

{
  undefined2 unaff_CS;
  long lVar1;
  undefined2 uVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  
  uVar4 = 0x1018;
  lVar1 = MAKEPROCINSTANCE(unaff_CS,DAT_10d8_3d38,0x1c10);
  if (lVar1 != 0) {
    uVar3 = 0x135;
    uVar2 = 0x32f0;
    uVar4 = GETACTIVEWINDOW(0x32f0,0x135,0,DAT_10d8_3d38,uVar4);
    DIALOGBOX(0x32f0,lVar1,uVar4,uVar2,uVar3);
    FREEPROCINSTANCE(0x32f0,(int)lVar1);
  }
  return;
}


