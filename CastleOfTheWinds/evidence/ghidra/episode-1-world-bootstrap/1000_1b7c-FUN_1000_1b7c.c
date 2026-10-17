// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:1b7c; signature and types are provisional.
// Calls: [USER::DRAWMENUBAR, USER::GETMENU, USER::CHECKMENUITEM, USER::ENABLEMENUITEM, USER::ENABLEWINDOW]
// Callers: [FUN_10b0_0ba6, FUN_1000_1e96]

undefined2 __stdcall16far FUN_1000_1b7c(int param_1)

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
    ENABLEMENUITEM(0x2cf0,1,0xbc);
    ENABLEMENUITEM(0x2cf0,1,0xae);
    ENABLEMENUITEM(0x2cf0,0x401,4);
    ENABLEMENUITEM(0x2cf0,1,0x76);
    ENABLEMENUITEM(0x2cf0,0x401,6);
    ENABLEMENUITEM(0x2cf0,0x401,7);
    uVar1 = 0;
    break;
  case 1:
    ENABLEMENUITEM(0x1000,0,0x68);
    ENABLEMENUITEM(0x2cf0,0,0xbc);
    ENABLEMENUITEM(0x2cf0,0,0xae);
    ENABLEMENUITEM(0x2cf0,0x400,4);
    ENABLEMENUITEM(0x2cf0,0x400,6);
    ENABLEMENUITEM(0x2cf0,0x400,7);
    uVar1 = 1;
    break;
  case 2:
    uVar2 = 0x2cf0;
    in_BX = CHECKMENUITEM(0x1000,-(DAT_10f8_01ca != 0) & 8,0xc1);
  default:
    goto switchD_1000_1ba6_caseD_3;
  }
  uVar2 = 0x2cf0;
  in_BX = ENABLEWINDOW(0x2cf0,uVar1);
switchD_1000_1ba6_caseD_3:
  if (param_1 != 0) {
    in_BX = DRAWMENUBAR(uVar2,DAT_10f8_4cc0);
  }
  return in_BX;
}


