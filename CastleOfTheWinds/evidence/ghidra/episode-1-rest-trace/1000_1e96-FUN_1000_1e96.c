// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:1e96; signature and types are provisional.
// Calls: [FUN_1008_336c, FUN_1088_0ab6, USER::INSERTMENU, USER::SETMENU, USER::SETSCROLLPOS, FUN_1018_0f06, USER::GETSUBMENU, FUN_1060_0000, USER::BRINGWINDOWTOTOP, USER::INVALIDATERECT, FUN_1000_1b7c, USER::REMOVEMENU, FUN_1000_23b4, USER::SETFOCUS, USER::SHOWWINDOW, USER::SETSCROLLRANGE]
// Callers: [WNDPROC, FUN_1090_268a, FUN_10b0_0ba6, FUN_1080_070a, FUN_1008_35b8, CREATECHARDLGPROC, FUN_1058_14f8, TEXTFILEWNDPROC, FUN_10a8_01e0, FUN_1080_118e, FUN_1058_155c, FUN_1038_04a4, FUN_1000_0000, FUN_1080_15a0]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

void __stdcall16far FUN_1000_1e96(uint param_1)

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
  uStack_4 = 0x10f8;
  uVar3 = _DAT_10f8_4eb6 & 0xff;
  _DAT_10f8_4eb6 = CONCAT11(DAT_10f8_4eb7,(char)param_1);
  switch(param_1 & 0xff) {
  case 1:
    if (uVar3 == 3) {
      DAT_10f8_3d84 = DAT_10f8_495a;
      DAT_10f8_4be8 = DAT_10f8_4ce2;
      DAT_10f8_3cf6 = DAT_10f8_4ce2 + DAT_10f8_4d68;
      DAT_10f8_4dde = DAT_10f8_495a + DAT_10f8_495e;
      SETSCROLLPOS(0x1000,1,DAT_10f8_4ce2,1);
      SETSCROLLPOS(0x2cf0,1,DAT_10f8_3d84,0);
      uVar4 = 0x2cf0;
      SHOWWINDOW(0x2cf0,0);
    }
    else if (uVar3 == 2) {
      iVar1 = GETSUBMENU(0x1000,5);
      REMOVEMENU(0x2cf0,0x400,5);
      FUN_1060_0000(local_54,0x203);
      if (iVar1 == 0) {
        uVar5 = 0x401;
        iVar1 = 0x76;
      }
      else {
        uVar5 = 0x410;
      }
      INSERTMENU(0x1060,local_54,unaff_SS,iVar1,uVar5,4);
      uVar6 = DAT_10f8_4eb0;
      uVar2 = GETSUBMENU(0x2cf0,4);
      uVar4 = DAT_10f8_4eb0;
      REMOVEMENU(0x2cf0,0x400,4);
      FUN_1060_0000(local_54,0x422);
      uVar5 = DAT_10f8_3d26;
      INSERTMENU(0x1060,local_54,unaff_SS,uVar2,0x410,4);
      FUN_1018_0f06(uVar5,uVar4,uVar6);
      uVar4 = 0x2cf0;
      uVar5 = DAT_10f8_4d88;
      SHOWWINDOW(0x1018,0);
      FUN_1000_23b4(0);
      if (DAT_10f8_05ae != -1) {
        uVar4 = 0x1088;
        FUN_1088_0ab6(uVar5);
      }
    }
    else {
      SETSCROLLRANGE(0x1000,0,DAT_10f8_0480 - DAT_10f8_4d68,0,1);
      SETSCROLLRANGE(0x2cf0,0,DAT_10f8_0482 - DAT_10f8_495e,0,0);
      SETSCROLLPOS(0x2cf0,1,DAT_10f8_4be8,1);
      uVar4 = 0x2cf0;
      SETSCROLLPOS(0x2cf0,1,DAT_10f8_3d84,0);
      FUN_1000_1b7c(param_1);
    }
    SETMENU(uVar4,DAT_10f8_3d26);
LAB_1000_2077:
    INVALIDATERECT(0x2cf0,0,0,0,DAT_10f8_4eae);
    goto LAB_1000_2085;
  case 2:
    iVar1 = GETSUBMENU(0x1000,5);
    REMOVEMENU(0x2cf0,0x400,5);
    FUN_1060_0000(local_124,0x203);
    if (iVar1 == 0) {
      uVar5 = 0x401;
      iVar1 = 0x76;
    }
    else {
      uVar5 = 0x410;
    }
    INSERTMENU(0x1060,local_124,unaff_SS,iVar1,uVar5,4);
    uVar5 = GETSUBMENU(0x2cf0,4);
    REMOVEMENU(0x2cf0,0x400,4);
    FUN_1060_0000(local_124,0x422);
    uVar4 = DAT_10f8_4eb0;
    INSERTMENU(0x1060,local_124,unaff_SS,uVar5,0x410,4);
    uVar5 = DAT_10f8_4cc0;
    SETMENU(0x2cf0,DAT_10f8_4eb0);
    FUN_1000_23b4(0);
    BRINGWINDOWTOTOP(0x2cf0,DAT_10f8_4d88,uVar5,uVar4);
    uVar5 = DAT_10f8_4d88;
    SHOWWINDOW(0x2cf0,5);
    INVALIDATERECT(0x2cf0,0,0,0,DAT_10f8_4d88);
    SETFOCUS(0x2cf0,DAT_10f8_4d88,uVar5);
  case 0:
    FUN_1000_1b7c(param_1);
    break;
  case 3:
    DAT_10f8_4ce2 = DAT_10f8_4be8;
    DAT_10f8_495a = DAT_10f8_3d84;
    DAT_10f8_4be8 = 0;
    DAT_10f8_3d84 = 0;
    uVar5 = DAT_10f8_4cc0;
    SETMENU(0x1000,DAT_10f8_4d8a);
    BRINGWINDOWTOTOP(0x2cf0,DAT_10f8_3d7a,uVar5);
    SHOWWINDOW(0x2cf0,5);
    uVar5 = 0x21e9;
    INVALIDATERECT(0x2cf0,0,0,0,DAT_10f8_3d7a);
    goto LAB_1000_20b3;
  case 4:
    if (uVar3 != 2) break;
    iVar1 = GETSUBMENU(0x1000,5);
    REMOVEMENU(0x2cf0,0x400,5);
    FUN_1060_0000(local_a4,0x203);
    if (iVar1 == 0) {
      uVar5 = 0x401;
      iVar1 = 0x76;
    }
    else {
      uVar5 = 0x410;
    }
    INSERTMENU(0x1060,local_a4,unaff_SS,iVar1,uVar5,5);
    uVar6 = DAT_10f8_4eb0;
    uVar2 = GETSUBMENU(0x2cf0,4);
    uVar4 = DAT_10f8_4eb0;
    REMOVEMENU(0x2cf0,0x400,4);
    FUN_1060_0000(local_a4,0x422);
    uVar5 = DAT_10f8_3d26;
    INSERTMENU(0x1060,local_a4,unaff_SS,uVar2,0x410,4);
    FUN_1018_0f06(uVar5,uVar4,uVar6);
    uVar4 = 0x2cf0;
    uVar5 = DAT_10f8_4d88;
    SHOWWINDOW(0x1018,0);
    FUN_1000_23b4(0);
    if (DAT_10f8_05ae != -1) {
      uVar4 = 0x1088;
      FUN_1088_0ab6(uVar5);
    }
    SETMENU(uVar4,DAT_10f8_3d26);
    if ((_DAT_10f8_4eb6 & 0x100) == 0) goto LAB_1000_2077;
LAB_1000_2085:
    if (DAT_10f8_4bea != 0) {
      INVALIDATERECT(0x2cf0,0,0,0,DAT_10f8_4bea);
    }
    uVar5 = DAT_10f8_4eae;
    if (DAT_10f8_4958 != 0) {
      INVALIDATERECT(0x2cf0,0,0,0,DAT_10f8_4958);
      uVar5 = DAT_10f8_4eae;
    }
LAB_1000_20b3:
    SETFOCUS(0x2cf0,uVar5);
    break;
  case 5:
  case 6:
  case 7:
    uVar4 = DAT_10f8_4eae;
    SETSCROLLRANGE(0x1000,1,0,0,1);
    uVar5 = DAT_10f8_4eae;
    SETSCROLLRANGE(0x2cf0,1,0,0,0);
    FUN_1008_336c(uVar5,uVar4);
    FUN_1000_1b7c(param_1);
    INVALIDATERECT(0x1008,1,0,0,DAT_10f8_4eae);
    if (DAT_10f8_4bea != 0) {
      INVALIDATERECT(0x2cf0,0,0,0,DAT_10f8_4bea);
    }
  default:
    break;
  }
  _DAT_10f8_4eb6 = CONCAT11(DAT_10f8_4eb7,(char)param_1);
  return;
}


