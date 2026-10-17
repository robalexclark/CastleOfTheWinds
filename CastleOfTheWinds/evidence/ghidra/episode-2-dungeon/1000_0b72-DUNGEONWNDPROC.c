// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:0b72; signature and types are provisional.
// Calls: [USER::SCROLLWINDOW, USER::GETCLIENTRECT, USER::BEGINPAINT, USER::SETSCROLLPOS, FUN_1020_0000, USER::SETSCROLLRANGE, FUN_1088_0000, USER::ENDPAINT, USER::SETCURSOR, USER::UPDATEWINDOW, FUN_1008_18b8, FUN_1020_081e, FUN_1020_0328, FUN_1020_04a4, FUN_1008_1b94, FUN_1008_35c6, USER::FILLRECT, USER::DEFWINDOWPROC]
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
  
  uVar4 = DAT_10d8_4cee;
  uVar3 = DAT_10d8_3d92;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_4 == 0x102) {
    if (DAT_10d8_4fce != '\x01') goto LAB_1000_0f85;
    uVar2 = FUN_1020_0000(param_3);
LAB_1000_0dcb:
    FUN_1020_04a4(uVar2);
    goto LAB_1000_0f85;
  }
  if (param_4 < 0x103) {
    if (param_4 == 1) {
      DAT_10d8_4fc6 = param_5;
      SETSCROLLRANGE(unaff_CS,1,0,0,1);
      SETSCROLLRANGE(0x32f0,1,0,0,0);
      goto LAB_1000_0f85;
    }
    if (param_4 == 5) {
      DAT_10d8_4e6e = param_2 >> 5;
      DAT_10d8_4a64 = param_1 >> 5;
      if (DAT_10d8_4fce == '\x03') {
        uVar3 = (uint)DAT_10d8_4e23 - DAT_10d8_4a64 / 2;
        if ((int)uVar3 < 0) {
          uVar3 = 0;
        }
        uVar4 = (uint)DAT_10d8_4e22 - DAT_10d8_4e6e / 2;
        DAT_10d8_4a60 = uVar3;
        DAT_10d8_4de8 = uVar4;
        if ((int)uVar4 < 0) {
          uVar4 = 0;
          DAT_10d8_4de8 = uVar4;
        }
      }
      else {
        uVar3 = (uint)DAT_10d8_4e23 - DAT_10d8_4a64 / 2;
        if ((int)uVar3 < 0) {
          uVar3 = 0;
        }
        uVar4 = (uint)DAT_10d8_4e22 - DAT_10d8_4e6e / 2;
        DAT_10d8_3d92 = uVar3;
        DAT_10d8_4cee = uVar4;
        if ((int)uVar4 < 0) {
          uVar4 = 0;
          DAT_10d8_4cee = uVar4;
        }
      }
      DAT_10d8_3d06 = uVar4 + DAT_10d8_4e6e;
      DAT_10d8_4ee4 = uVar3 + DAT_10d8_4a64;
      if (DAT_10d8_4e6e < 5) {
        DAT_10d8_0242 = 0;
        DAT_10d8_0246 = 1;
      }
      else {
        DAT_10d8_0242 = 3;
        DAT_10d8_0246 = param_2 >> 6;
      }
      if (DAT_10d8_4a64 < 5) {
        DAT_10d8_0244 = 0;
        DAT_10d8_0248 = 1;
      }
      else {
        DAT_10d8_0244 = 3;
        DAT_10d8_0248 = param_1 >> 6;
      }
      if (DAT_10d8_4fce == '\x01') {
        SETSCROLLRANGE(unaff_CS,0,DAT_10d8_0388 - DAT_10d8_4e6e,0,1);
        SETSCROLLRANGE(0x32f0,0,DAT_10d8_038a - DAT_10d8_4a64,0,0);
        SETSCROLLPOS(0x32f0,1,DAT_10d8_4cee,1);
        SETSCROLLPOS(0x32f0,1,DAT_10d8_3d92,0);
      }
      goto LAB_1000_0f85;
    }
    if (param_4 != 0xf) {
      if (((param_4 != 0x100) || (param_3 < 0x21)) || (7 < param_3 - 0x21)) goto LAB_1000_0f96;
      uVar2 = FUN_1020_0328(param_3);
      goto LAB_1000_0dcb;
    }
    if (DAT_10d8_4fce == '\x01') {
      FUN_1088_0000(0,param_5);
      goto LAB_1000_0f85;
    }
    if (DAT_10d8_4fce == '\x04') {
      if ((DAT_10d8_4fcf & 1) == 0) goto LAB_1000_0d68;
    }
    else {
      if (DAT_10d8_4fce == '\x05') {
LAB_1000_0d68:
        FUN_1008_18b8();
        goto LAB_1000_0f85;
      }
      if (DAT_10d8_4fce != '\x06') {
        if (DAT_10d8_4fce != '\a') goto LAB_1000_0f96;
        GETCLIENTRECT(unaff_CS,local_c,unaff_SS);
        iVar1 = BEGINPAINT(0x32f0,local_2c,unaff_SS,param_5);
        if (iVar1 != 0) {
          FILLRECT(0x32f0,DAT_10d8_3cf2,local_c,unaff_SS);
          ENDPAINT(0x32f0,local_2c,unaff_SS);
        }
        goto LAB_1000_0f85;
      }
    }
    FUN_1008_1b94();
    goto LAB_1000_0f85;
  }
  uVar2 = param_5;
  if (param_4 != 0x115) {
    if (0x115 < param_4) {
      if (param_4 == 0x200) {
        SETCURSOR();
      }
      else if ((param_4 == 0x200) || (4 < param_4 - 0x201)) goto LAB_1000_0f96;
      if (DAT_10d8_4fce == '\x01') {
        FUN_1020_081e(param_1,param_2,param_3,param_4);
      }
      goto LAB_1000_0f85;
    }
    if (param_4 != 0x114) {
LAB_1000_0f96:
      DEFWINDOWPROC(unaff_CS,param_1,param_2,param_3,param_4);
      return;
    }
    if (DAT_10d8_4fce != '\x01') goto LAB_1000_0f85;
    switch(param_3) {
    case 0:
      if (DAT_10d8_3d92 == 0) goto switchD_1000_0e01_caseD_6;
      DAT_10d8_3d92 = DAT_10d8_3d92 - 1;
      break;
    case 1:
      uVar4 = DAT_10d8_3d92 + 1;
      goto LAB_1000_0e53;
    case 2:
      if (DAT_10d8_3d92 < DAT_10d8_4a64) goto switchD_1000_0e01_caseD_6;
      DAT_10d8_3d92 = DAT_10d8_3d92 - DAT_10d8_4a64;
      break;
    case 3:
      uVar4 = DAT_10d8_4a64 + DAT_10d8_3d92;
LAB_1000_0e53:
      DAT_10d8_3d92 =
           ((DAT_10d8_038a - DAT_10d8_4a64) - uVar4 & -(uint)(DAT_10d8_038a - DAT_10d8_4a64 < uVar4)
           ) + uVar4;
      break;
    case 4:
      DAT_10d8_3d92 = param_1;
      break;
    case 6:
switchD_1000_0e01_caseD_6:
      DAT_10d8_3d92 = 0;
      break;
    case 7:
      DAT_10d8_3d92 = DAT_10d8_038a - DAT_10d8_4a64;
    }
    DAT_10d8_4ee4 = DAT_10d8_4a64 + DAT_10d8_3d92;
    SCROLLWINDOW(0x1000,0,0,0,0,0,(uVar3 - DAT_10d8_3d92) * 0x20);
    uVar5 = 0;
    uVar3 = DAT_10d8_3d92;
    goto LAB_1000_0e9f;
  }
  if (DAT_10d8_4fce != '\x01') goto LAB_1000_0f85;
  switch(param_3) {
  case 0:
    if (DAT_10d8_4cee == 0) goto switchD_1000_0ec9_caseD_6;
    DAT_10d8_4cee = DAT_10d8_4cee - 1;
    break;
  case 1:
    uVar3 = DAT_10d8_4cee + 1;
    goto LAB_1000_0f1b;
  case 2:
    if (DAT_10d8_4cee < DAT_10d8_4e6e) goto switchD_1000_0ec9_caseD_6;
    DAT_10d8_4cee = DAT_10d8_4cee - DAT_10d8_4e6e;
    break;
  case 3:
    uVar3 = DAT_10d8_4e6e + DAT_10d8_4cee;
LAB_1000_0f1b:
    DAT_10d8_4cee =
         ((DAT_10d8_0388 - DAT_10d8_4e6e) - uVar3 & -(uint)(DAT_10d8_0388 - DAT_10d8_4e6e < uVar3))
         + uVar3;
    break;
  case 4:
    DAT_10d8_4cee = param_1;
    break;
  case 6:
switchD_1000_0ec9_caseD_6:
    DAT_10d8_4cee = 0;
    break;
  case 7:
    DAT_10d8_4cee = DAT_10d8_0388 - DAT_10d8_4e6e;
  }
  DAT_10d8_3d06 = DAT_10d8_4e6e + DAT_10d8_4cee;
  SCROLLWINDOW(0x1000,0,0,0,0,(uVar4 - DAT_10d8_4cee) * 0x20,0);
  uVar5 = 1;
  uVar3 = DAT_10d8_4cee;
LAB_1000_0e9f:
  uVar6 = param_5;
  SETSCROLLPOS(0x32f0,1,uVar3,uVar5);
  UPDATEWINDOW(0x32f0,param_5,uVar6,uVar2);
LAB_1000_0f85:
  if (DAT_10d8_4fce == '\x04') {
    FUN_1008_35c6();
  }
  return;
}


