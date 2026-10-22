// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:1e7a; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, FUN_1048_0000, USER::INSERTMENU, USER::SETSCROLLPOS, USER::SETMENU, USER::SHOWWINDOW, FUN_1000_238c, USER::BRINGWINDOWTOTOP, USER::SETFOCUS, USER::REMOVEMENU, FUN_1008_337a, FUN_1070_0baa, USER::SETSCROLLRANGE, FUN_1000_1b60, USER::GETSUBMENU, FUN_10c0_0f06]
// Callers: [WNDPROC, FUN_1008_35c6, FUN_1068_14a6, TEXTFILEWNDPROC, FUN_1040_14f6, FUN_1040_155a, FUN_1068_070a, FUN_1098_0ba6, FUN_1090_01e0, FUN_1020_04a4, CREATECHARDLGPROC, FUN_1068_1094, FUN_1078_484a, FUN_1000_0000]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

void __stdcall16far FUN_1000_1e7a(uint param_1)

{
  int iVar1;
  undefined2 uVar2;
  uint uVar3;
  int unaff_BP;
  undefined2 uVar4;
  undefined2 unaff_SS;
  undefined2 uVar5;
  undefined2 uVar6;
  undefined1 local_124 [128];
  undefined1 local_a4 [80];
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar3 = _DAT_10d8_4fce & 0xff;
  _DAT_10d8_4fce = CONCAT11(DAT_10d8_4fcf,(char)param_1);
  switch(param_1 & 0xff) {
  case 1:
    if (uVar3 == 3) {
      DAT_10d8_3d92 = DAT_10d8_4a60;
      DAT_10d8_4cee = DAT_10d8_4de8;
      DAT_10d8_3d06 = DAT_10d8_4de8 + DAT_10d8_4e6e;
      DAT_10d8_4ee4 = DAT_10d8_4a60 + DAT_10d8_4a64;
      SETSCROLLPOS(0x1000,1,DAT_10d8_4de8,1);
      SETSCROLLPOS(0x32f0,1,DAT_10d8_3d92,0);
      uVar4 = 0x32f0;
      SHOWWINDOW(0x32f0,0);
    }
    else if (uVar3 == 2) {
      iVar1 = GETSUBMENU(0x1000,5);
      REMOVEMENU(0x32f0,0x400,5);
      FUN_1048_0000(local_54,0x203);
      if (iVar1 == 0) {
        uVar5 = 0x401;
        iVar1 = 0x76;
      }
      else {
        uVar5 = 0x410;
      }
      INSERTMENU(0x1048,local_54,unaff_SS,iVar1,uVar5,4);
      uVar6 = DAT_10d8_4fc8;
      uVar2 = GETSUBMENU(0x32f0,4);
      uVar4 = DAT_10d8_4fc8;
      REMOVEMENU(0x32f0,0x400,4);
      FUN_1048_0000(local_54,0x422);
      uVar5 = DAT_10d8_3d36;
      INSERTMENU(0x1048,local_54,unaff_SS,uVar2,0x410,4);
      FUN_10c0_0f06(uVar5,uVar4,uVar6);
      uVar4 = 0x32f0;
      uVar5 = DAT_10d8_4e8e;
      SHOWWINDOW(0x10c0,0);
      FUN_1000_238c(0);
      if (DAT_10d8_04d2 != -1) {
        uVar4 = 0x1070;
        FUN_1070_0baa(uVar5);
      }
    }
    else {
      SETSCROLLRANGE(0x1000,0,DAT_10d8_0388 - DAT_10d8_4e6e,0,1);
      SETSCROLLRANGE(0x32f0,0,DAT_10d8_038a - DAT_10d8_4a64,0,0);
      SETSCROLLPOS(0x32f0,1,DAT_10d8_4cee,1);
      uVar4 = 0x32f0;
      SETSCROLLPOS(0x32f0,1,DAT_10d8_3d92,0);
      FUN_1000_1b60(param_1);
    }
    SETMENU(uVar4,DAT_10d8_3d36);
LAB_1000_2053:
    INVALIDATERECT(0x32f0,0,0,0,DAT_10d8_4fc6);
    goto LAB_1000_2061;
  case 2:
    iVar1 = GETSUBMENU(0x1000,5);
    REMOVEMENU(0x32f0,0x400,5);
    FUN_1048_0000(local_124,0x203);
    if (iVar1 == 0) {
      uVar5 = 0x401;
      iVar1 = 0x76;
    }
    else {
      uVar5 = 0x410;
    }
    INSERTMENU(0x1048,local_124,unaff_SS,iVar1,uVar5,4);
    uVar5 = GETSUBMENU(0x32f0,4);
    REMOVEMENU(0x32f0,0x400,4);
    FUN_1048_0000(local_124,0x422);
    uVar4 = DAT_10d8_4fc8;
    INSERTMENU(0x1048,local_124,unaff_SS,uVar5,0x410,4);
    uVar5 = DAT_10d8_4dc6;
    SETMENU(0x32f0,DAT_10d8_4fc8);
    FUN_1000_238c(0);
    BRINGWINDOWTOTOP(0x32f0,DAT_10d8_4e8e,uVar5,uVar4);
    uVar5 = DAT_10d8_4e8e;
    SHOWWINDOW(0x32f0,5);
    INVALIDATERECT(0x32f0,0,0,0,DAT_10d8_4e8e);
    SETFOCUS(0x32f0,DAT_10d8_4e8e,uVar5);
  case 0:
    FUN_1000_1b60(param_1);
    break;
  case 3:
    DAT_10d8_4de8 = DAT_10d8_4cee;
    DAT_10d8_4a60 = DAT_10d8_3d92;
    DAT_10d8_4cee = 0;
    DAT_10d8_3d92 = 0;
    uVar5 = DAT_10d8_4dc6;
    SETMENU(0x1000,DAT_10d8_4e90);
    BRINGWINDOWTOTOP(0x32f0,DAT_10d8_3d8a,uVar5);
    SHOWWINDOW(0x32f0,5);
    uVar5 = 0x21c5;
    INVALIDATERECT(0x32f0,0,0,0,DAT_10d8_3d8a);
    goto LAB_1000_208f;
  case 4:
    if (uVar3 != 2) break;
    iVar1 = GETSUBMENU(0x1000,5);
    REMOVEMENU(0x32f0,0x400,5);
    FUN_1048_0000(local_a4,0x203);
    if (iVar1 == 0) {
      uVar5 = 0x401;
      iVar1 = 0x76;
    }
    else {
      uVar5 = 0x410;
    }
    INSERTMENU(0x1048,local_a4,unaff_SS,iVar1,uVar5,5);
    uVar6 = DAT_10d8_4fc8;
    uVar2 = GETSUBMENU(0x32f0,4);
    uVar4 = DAT_10d8_4fc8;
    REMOVEMENU(0x32f0,0x400,4);
    FUN_1048_0000(local_a4,0x422);
    uVar5 = DAT_10d8_3d36;
    INSERTMENU(0x1048,local_a4,unaff_SS,uVar2,0x410,4);
    FUN_10c0_0f06(uVar5,uVar4,uVar6);
    uVar4 = 0x32f0;
    uVar5 = DAT_10d8_4e8e;
    SHOWWINDOW(0x10c0,0);
    FUN_1000_238c(0);
    if (DAT_10d8_04d2 != -1) {
      uVar4 = 0x1070;
      FUN_1070_0baa(uVar5);
    }
    SETMENU(uVar4,DAT_10d8_3d36);
    if ((_DAT_10d8_4fce & 0x100) == 0) goto LAB_1000_2053;
LAB_1000_2061:
    if (DAT_10d8_4cf0 != 0) {
      INVALIDATERECT(0x32f0,0,0,0,DAT_10d8_4cf0);
    }
    uVar5 = DAT_10d8_4fc6;
    if (DAT_10d8_4a5e != 0) {
      INVALIDATERECT(0x32f0,0,0,0,DAT_10d8_4a5e);
      uVar5 = DAT_10d8_4fc6;
    }
LAB_1000_208f:
    SETFOCUS(0x32f0,uVar5);
    break;
  case 5:
  case 6:
  case 7:
    uVar4 = DAT_10d8_4fc6;
    SETSCROLLRANGE(0x1000,1,0,0,1);
    uVar5 = DAT_10d8_4fc6;
    SETSCROLLRANGE(0x32f0,1,0,0,0);
    FUN_1008_337a(uVar5,uVar4);
    FUN_1000_1b60(param_1);
    INVALIDATERECT(0x1008,1,0,0,DAT_10d8_4fc6);
    if (DAT_10d8_4cf0 != 0) {
      INVALIDATERECT(0x32f0,0,0,0,DAT_10d8_4cf0);
    }
  default:
    break;
  }
  _DAT_10d8_4fce = CONCAT11(DAT_10d8_4fcf,(char)param_1);
  return;
}


