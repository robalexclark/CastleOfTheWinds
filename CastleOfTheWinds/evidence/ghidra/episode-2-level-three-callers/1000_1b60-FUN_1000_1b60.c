// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:1b60; signature and types are provisional.
// Calls: [USER::DRAWMENUBAR, USER::GETMENU, USER::CHECKMENUITEM, USER::ENABLEMENUITEM, USER::ENABLEWINDOW]
// Callers: [FUN_1000_1e7a, FUN_1098_0ba6]

undefined2 __stdcall16far FUN_1000_1b60(int param_1)

{
  undefined2 uVar1;
  undefined2 in_BX;
  undefined2 uVar2;
  
  GETMENU();
  uVar2 = 0x1000;
  switch(param_1) {
  case 0:
  case 5:
  case 6:
    ENABLEMENUITEM(0x1000,1,0x68);
    ENABLEMENUITEM(0x32f0,1,0xbc);
    ENABLEMENUITEM(0x32f0,1,0xae);
    ENABLEMENUITEM(0x32f0,0x401,4);
    ENABLEMENUITEM(0x32f0,1,0x76);
    ENABLEMENUITEM(0x32f0,0x401,6);
    ENABLEMENUITEM(0x32f0,0x401,7);
    uVar1 = 0;
    break;
  case 1:
    ENABLEMENUITEM(0x1000,0,0x68);
    ENABLEMENUITEM(0x32f0,0,0xbc);
    ENABLEMENUITEM(0x32f0,0,0xae);
    ENABLEMENUITEM(0x32f0,0x400,4);
    ENABLEMENUITEM(0x32f0,0x400,6);
    ENABLEMENUITEM(0x32f0,0x400,7);
    uVar1 = 1;
    break;
  case 2:
    uVar2 = 0x32f0;
    in_BX = CHECKMENUITEM(0x1000,-(DAT_10d8_0786 != 0) & 8,0xc1);
  default:
    goto switchD_1000_1b8a_caseD_3;
  }
  uVar2 = 0x32f0;
  in_BX = ENABLEWINDOW(0x32f0,uVar1);
switchD_1000_1b8a_caseD_3:
  if (param_1 != 0) {
    in_BX = DRAWMENUBAR(uVar2,DAT_10d8_4dc6);
  }
  return in_BX;
}


