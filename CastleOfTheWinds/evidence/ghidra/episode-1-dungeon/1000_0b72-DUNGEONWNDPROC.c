// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:0b72; signature and types are provisional.
// Calls: [USER::SCROLLWINDOW, FUN_10a0_0000, USER::GETCLIENTRECT, USER::SETSCROLLPOS, FUN_1008_35b8, USER::UPDATEWINDOW, FUN_1038_081e, USER::SETSCROLLRANGE, FUN_1038_0000, USER::DEFWINDOWPROC, USER::ENDPAINT, FUN_1008_1b94, FUN_1038_04a4, FUN_1008_18b8, USER::BEGINPAINT, FUN_1038_0328, USER::FILLRECT, USER::SETCURSOR]
// Callers: []

void __stdcall16far
DUNGEONWNDPROC(uint param_1,uint param_2,uint param_3,uint param_4,undefined2 param_5)

{
  int iVar1;
  undefined2 uVar2;
  uint uVar3;
  uint uVar4;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined2 uVar5;
  undefined2 uVar6;
  undefined1 local_2c [32];
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  uVar4 = DAT_10f8_4be8;
  uVar3 = DAT_10f8_3d84;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (param_4 == 0x102) {
    if (DAT_10f8_4eb6 != '\x01') goto LAB_1000_0fa1;
    uVar2 = FUN_1038_0000(param_3);
LAB_1000_0dcb:
    FUN_1038_04a4(uVar2);
    goto LAB_1000_0fa1;
  }
  if (param_4 < 0x103) {
    if (param_4 == 1) {
      DAT_10f8_4eae = param_5;
      SETSCROLLRANGE(unaff_CS,1,0,0,1);
      SETSCROLLRANGE(0x2cf0,1,0,0,0);
      goto LAB_1000_0fa1;
    }
    if (param_4 == 5) {
      DAT_10f8_4d68 = param_2 >> 5;
      DAT_10f8_495e = param_1 >> 5;
      if (DAT_10f8_4eb6 == '\x03') {
        uVar3 = (uint)DAT_10f8_4d1d - DAT_10f8_495e / 2;
        if ((int)uVar3 < 0) {
          uVar3 = 0;
        }
        uVar4 = (uint)DAT_10f8_4d1c - DAT_10f8_4d68 / 2;
        DAT_10f8_495a = uVar3;
        DAT_10f8_4ce2 = uVar4;
        if ((int)uVar4 < 0) {
          uVar4 = 0;
          DAT_10f8_4ce2 = uVar4;
        }
      }
      else {
        uVar3 = (uint)DAT_10f8_4d1d - DAT_10f8_495e / 2;
        if ((int)uVar3 < 0) {
          uVar3 = 0;
        }
        uVar4 = (uint)DAT_10f8_4d1c - DAT_10f8_4d68 / 2;
        DAT_10f8_3d84 = uVar3;
        DAT_10f8_4be8 = uVar4;
        if ((int)uVar4 < 0) {
          uVar4 = 0;
          DAT_10f8_4be8 = uVar4;
        }
      }
      DAT_10f8_3cf6 = uVar4 + DAT_10f8_4d68;
      DAT_10f8_4dde = uVar3 + DAT_10f8_495e;
      if (DAT_10f8_4d68 < 5) {
        DAT_10f8_0334 = 0;
        DAT_10f8_0338 = 1;
      }
      else {
        DAT_10f8_0334 = 3;
        DAT_10f8_0338 = param_2 >> 6;
      }
      if (DAT_10f8_495e < 5) {
        DAT_10f8_0336 = 0;
        DAT_10f8_033a = 1;
      }
      else {
        DAT_10f8_0336 = 3;
        DAT_10f8_033a = param_1 >> 6;
      }
      if (DAT_10f8_4eb6 == '\x01') {
        SETSCROLLRANGE(unaff_CS,0,DAT_10f8_0480 - DAT_10f8_4d68,0,1);
        SETSCROLLRANGE(0x2cf0,0,DAT_10f8_0482 - DAT_10f8_495e,0,0);
        SETSCROLLPOS(0x2cf0,1,DAT_10f8_4be8,1);
        SETSCROLLPOS(0x2cf0,1,DAT_10f8_3d84,0);
      }
      goto LAB_1000_0fa1;
    }
    if (param_4 != 0xf) {
      if (((param_4 != 0x100) || (param_3 < 0x21)) || (7 < param_3 - 0x21)) goto LAB_1000_0fb2;
      uVar2 = FUN_1038_0328(param_3);
      goto LAB_1000_0dcb;
    }
    if (DAT_10f8_4eb6 == '\x01') {
      FUN_10a0_0000(0,param_5);
      goto LAB_1000_0fa1;
    }
    if (DAT_10f8_4eb6 == '\x04') {
      if ((DAT_10f8_4eb7 & 1) == 0) goto LAB_1000_0d68;
    }
    else {
      if (DAT_10f8_4eb6 == '\x05') {
LAB_1000_0d68:
        FUN_1008_18b8();
        goto LAB_1000_0fa1;
      }
      if (DAT_10f8_4eb6 != '\x06') {
        if (DAT_10f8_4eb6 != '\a') goto LAB_1000_0fb2;
        GETCLIENTRECT(unaff_CS,local_c,unaff_SS);
        iVar1 = BEGINPAINT(0x2cf0,local_2c,unaff_SS,param_5);
        if (iVar1 != 0) {
          FILLRECT(0x2cf0,DAT_10f8_3ce2,local_c,unaff_SS);
          ENDPAINT(0x2cf0,local_2c,unaff_SS);
        }
        goto LAB_1000_0fa1;
      }
    }
    FUN_1008_1b94();
    goto LAB_1000_0fa1;
  }
  uVar2 = param_5;
  if (param_4 == 0x115) {
    if (DAT_10f8_4eb6 != '\x01') goto LAB_1000_0fa1;
    switch(param_3) {
    case 0:
      if (DAT_10f8_4be8 == 0) goto switchD_1000_0ed7_caseD_6;
      DAT_10f8_4be8 = DAT_10f8_4be8 - 1;
      break;
    case 1:
      uVar3 = DAT_10f8_4be8 + 1;
      DAT_10f8_4be8 =
           ((DAT_10f8_0480 - DAT_10f8_4d68) - uVar3 & -(uint)(DAT_10f8_0480 - DAT_10f8_4d68 < uVar3)
           ) + uVar3;
      break;
    case 2:
      if (DAT_10f8_4be8 < DAT_10f8_4d68) goto switchD_1000_0ed7_caseD_6;
      DAT_10f8_4be8 = DAT_10f8_4be8 - DAT_10f8_4d68;
      break;
    case 3:
      uVar3 = -(DAT_10f8_4d68 - DAT_10f8_0480);
      DAT_10f8_4be8 =
           (DAT_10f8_4d68 + DAT_10f8_4be8 + (DAT_10f8_4d68 - DAT_10f8_0480) &
           -(uint)(DAT_10f8_4d68 + DAT_10f8_4be8 < uVar3)) + uVar3;
      break;
    case 4:
      DAT_10f8_4be8 = param_1;
      break;
    case 6:
switchD_1000_0ed7_caseD_6:
      DAT_10f8_4be8 = 0;
      break;
    case 7:
      DAT_10f8_4be8 = DAT_10f8_0480 - DAT_10f8_4d68;
    }
    DAT_10f8_3cf6 = DAT_10f8_4d68 + DAT_10f8_4be8;
    SCROLLWINDOW(0x1000,0,0,0,0,(uVar4 - DAT_10f8_4be8) * 0x20,0);
    uVar5 = 1;
    uVar3 = DAT_10f8_4be8;
  }
  else {
    if (0x115 < param_4) {
      if (param_4 == 0x200) {
        SETCURSOR();
      }
      else if ((param_4 == 0x200) || (4 < param_4 - 0x201)) goto LAB_1000_0fb2;
      if (DAT_10f8_4eb6 == '\x01') {
        FUN_1038_081e(param_1,param_2,param_3,param_4);
      }
      goto LAB_1000_0fa1;
    }
    if (param_4 != 0x114) {
LAB_1000_0fb2:
      DEFWINDOWPROC(unaff_CS,param_1,param_2,param_3,param_4);
      return;
    }
    if (DAT_10f8_4eb6 != '\x01') goto LAB_1000_0fa1;
    switch(param_3) {
    case 0:
      if (DAT_10f8_3d84 == 0) goto switchD_1000_0e01_caseD_6;
      DAT_10f8_3d84 = DAT_10f8_3d84 - 1;
      break;
    case 1:
      uVar4 = DAT_10f8_3d84 + 1;
      DAT_10f8_3d84 =
           ((DAT_10f8_0482 - DAT_10f8_495e) - uVar4 & -(uint)(DAT_10f8_0482 - DAT_10f8_495e < uVar4)
           ) + uVar4;
      break;
    case 2:
      if (DAT_10f8_3d84 < DAT_10f8_495e) goto switchD_1000_0e01_caseD_6;
      DAT_10f8_3d84 = DAT_10f8_3d84 - DAT_10f8_495e;
      break;
    case 3:
      uVar4 = -(DAT_10f8_495e - DAT_10f8_0482);
      DAT_10f8_3d84 =
           (DAT_10f8_495e + DAT_10f8_3d84 + (DAT_10f8_495e - DAT_10f8_0482) &
           -(uint)(DAT_10f8_495e + DAT_10f8_3d84 < uVar4)) + uVar4;
      break;
    case 4:
      DAT_10f8_3d84 = param_1;
      break;
    case 6:
switchD_1000_0e01_caseD_6:
      DAT_10f8_3d84 = 0;
      break;
    case 7:
      DAT_10f8_3d84 = DAT_10f8_0482 - DAT_10f8_495e;
    }
    DAT_10f8_4dde = DAT_10f8_495e + DAT_10f8_3d84;
    SCROLLWINDOW(0x1000,0,0,0,0,0,(uVar3 - DAT_10f8_3d84) * 0x20);
    uVar5 = 0;
    uVar3 = DAT_10f8_3d84;
  }
  uVar6 = param_5;
  SETSCROLLPOS(0x2cf0,1,uVar3,uVar5);
  UPDATEWINDOW(0x2cf0,param_5,uVar6,uVar2);
LAB_1000_0fa1:
  if (DAT_10f8_4eb6 == '\x04') {
    FUN_1008_35b8();
  }
  return;
}


