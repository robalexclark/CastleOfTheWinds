// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1030:1b90; signature and types are provisional.
// Calls: [KERNEL::FREEPROCINSTANCE, USER::DIALOGBOX, KERNEL::MAKEPROCINSTANCE, USER::GETACTIVEWINDOW]
// Callers: [WNDPROC]

void __cdecl16far FUN_1030_1b90(void)

{
  undefined2 unaff_CS;
  long lVar1;
  undefined2 uVar2;
  undefined2 uVar3;
  undefined2 uVar4;
  
  uVar4 = 0x1030;
  lVar1 = MAKEPROCINSTANCE(unaff_CS,DAT_10f8_3d28,0x1be6);
  if (lVar1 != 0) {
    uVar3 = 0x135;
    uVar2 = 0x2cf0;
    uVar4 = GETACTIVEWINDOW(0x2cf0,0x135,0,DAT_10f8_3d28,uVar4);
    DIALOGBOX(0x2cf0,lVar1,uVar4,uVar2,uVar3);
    FREEPROCINSTANCE(0x2cf0,(int)lVar1);
  }
  return;
}


