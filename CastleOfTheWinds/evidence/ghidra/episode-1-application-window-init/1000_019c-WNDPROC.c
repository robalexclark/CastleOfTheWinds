// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:019c; signature and types are provisional.
// Calls: [KERNEL::FREEPROCINSTANCE, FUN_1018_0f7a, FUN_1028_0692, FUN_1010_0846, FUN_1038_04a4, USER::GETCURSORPOS, FUN_1008_29e6, FUN_1038_0000, FUN_1068_1b7c, KERNEL::GLOBALCOMPACT, USER::GETDC, USER::RELEASEDC, USER::CHECKMENUITEM, FUN_1030_1b90, FUN_1028_143a, FUN_1000_1dbe, USER::SENDMESSAGE, FUN_1060_0000, USER::DEFWINDOWPROC, USER::GETASYNCKEYSTATE, FUN_10b0_2cf2, USER::GETSYSTEMMETRICS, FUN_1020_0956, USER::MOVEWINDOW, USER::DESTROYWINDOW, FUN_10a8_00e4, FUN_1000_2406, FUN_1058_038e, FUN_10a0_20f2, FUN_10b0_0ba6, FUN_1000_1d32, USER::GETMENU, FUN_10b0_0000, FUN_1008_1d4c, USER::DIALOGBOX, USER::POSTQUITMESSAGE, USER::SETCURSORPOS, FUN_1000_2348, FUN_1000_1e96, FUN_1000_1ab8, USER::INVALIDATERECT, FUN_1028_0000, FUN_1088_2134, FUN_10a0_1c4e, FUN_1000_1cb4, USER::SETCURSOR, FUN_1008_0af0, USER::MESSAGEBOX, USER::CLIENTTOSCREEN, FUN_1068_1522, FUN_10b0_215a, KERNEL::MAKEPROCINSTANCE, FUN_1000_23b4]
// Callers: []

/* WARNING: Removing unreachable block (ram,0x1000029e) */

void __stdcall16far WNDPROC(int param_1,int param_2,int param_3,uint param_4,undefined2 param_5)

{
  char cVar1;
  uint uVar2;
  undefined1 uVar3;
  int unaff_BP;
  undefined2 *puVar4;
  int iVar5;
  int iVar6;
  undefined1 *puVar7;
  undefined2 unaff_CS;
  undefined2 uVar8;
  undefined2 unaff_SS;
  long lVar9;
  ulong uVar10;
  undefined2 uVar11;
  undefined2 uVar12;
  undefined2 uVar13;
  undefined1 local_64 [80];
  undefined2 local_14;
  undefined2 local_12;
  int local_10;
  int local_e;
  undefined1 local_c [2];
  int local_a;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  uVar2 = DAT_10f8_01ca;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (param_4 == 0x1c) {
    return;
  }
  if (param_4 < 0x1d) {
    unaff_CS = 0x1000;
    uVar8 = 0x1000;
    switch(param_4) {
    case 1:
      DAT_10f8_4cc0 = param_5;
      FUN_1010_0846(&local_14);
      FUN_1058_038e(local_14,local_12);
      DAT_10f8_4eac = DAT_10f8_3d72;
      SETCURSOR(0x1058,DAT_10f8_3d72);
      uVar13 = 0x1030;
      uVar12 = 0xdc;
      uVar8 = DAT_10f8_3d28;
      lVar9 = MAKEPROCINSTANCE(0x2cf0,DAT_10f8_3d28,0xdc);
      uVar11 = (undefined2)((ulong)lVar9 >> 0x10);
      local_6 = uVar11;
      if (lVar9 != 0) {
        uVar12 = DAT_10f8_3d28;
        DIALOGBOX(0x2cf0,lVar9,param_5,0x130,0);
        FREEPROCINSTANCE(0x2cf0,(int)lVar9);
        uVar8 = uVar11;
      }
      uVar11 = 0;
      uVar10 = GLOBALCOMPACT(0x2cf0,0);
      if (uVar10 < 0x4b000) {
        DAT_10f8_4c6e = 1;
      }
      DAT_10f8_4136 = GETSYSTEMMETRICS(0x2cf0,0x13,uVar11,uVar8,uVar12,uVar13);
      return;
    case 2:
      if (DAT_10f8_009a != 0) {
        FUN_1000_1dbe(0,0,2);
      }
      FUN_10b0_215a();
      FUN_10b0_2cf2();
      iVar5 = 0x10b0;
      FUN_10a0_20f2();
      if (DAT_10f8_4d88 != 0) {
        iVar5 = DAT_10f8_4d88;
        DESTROYWINDOW(0x10a0,DAT_10f8_4d88);
      }
      FUN_1008_1d4c(iVar5);
      FUN_1008_0af0();
      POSTQUITMESSAGE(0x1008,0);
      return;
    case 5:
      FUN_1000_23b4(param_3 == 1);
      DAT_10f8_4128 = param_1;
      DAT_10f8_412a = param_2;
      FUN_1000_1ab8(param_2 + DAT_10f8_4134 * -5 + -2,(uint)(param_1 * 3) >> 2);
      iVar5 = 0;
      if (0 < DAT_10f8_4cbc) {
        puVar4 = (undefined2 *)&DAT_10f8_4b60;
        do {
          unaff_CS = 0x1020;
          FUN_1020_0956(*puVar4);
          puVar4 = (undefined2 *)((int)puVar4 + 0x11);
          iVar5 = iVar5 + 1;
        } while (iVar5 < DAT_10f8_4cbc);
      }
      uVar8 = unaff_CS;
      if (DAT_10f8_3d7a != 0) {
        uVar8 = 0x2cf0;
        MOVEWINDOW(unaff_CS,1,DAT_10f8_412a,DAT_10f8_4128,0,0);
      }
      if (DAT_10f8_4d88 == 0) {
        return;
      }
      MOVEWINDOW(uVar8,1,DAT_10f8_412a,DAT_10f8_4128,0,0);
      return;
    case 7:
      goto switchD_1000_01c6_caseD_7;
    case 0x10:
      if ((((DAT_10f8_4eb6 == '\x01') || (DAT_10f8_4eb6 == '\x02')) ||
          (unaff_CS = uVar8, DAT_10f8_4eb6 == '\x03')) &&
         ((DAT_10f8_3cfa != DAT_10f8_0834 || (unaff_CS = uVar8, DAT_10f8_3cfc != DAT_10f8_0836)))) {
        FUN_1060_0000(local_64,0x293);
        unaff_CS = 0x2cf0;
        uVar8 = DAT_10f8_4cc0;
        iVar5 = MESSAGEBOX(0x1060,0x13,0xb8,0x10f8,local_64,unaff_SS);
        if (iVar5 == 6) {
          if (DAT_10f8_4eb6 != '\x01') {
            FUN_1000_1e96(1);
          }
          unaff_CS = 0x10b0;
          iVar5 = FUN_10b0_0000(uVar8);
        }
        else {
          iVar5 = iVar5 + -2;
        }
        if (iVar5 == 0) {
          return;
        }
      }
      break;
    case 0x11:
      if ((((DAT_10f8_4eb6 == '\x01') || (DAT_10f8_4eb6 == '\x02')) || (DAT_10f8_4eb6 == '\x03')) &&
         ((DAT_10f8_3cfa != DAT_10f8_0834 || (unaff_CS = uVar8, DAT_10f8_3cfc != DAT_10f8_0836)))) {
        FUN_1060_0000(local_64,0x293);
        uVar8 = DAT_10f8_4cc0;
        iVar5 = MESSAGEBOX(0x1060,0x13,0xb8,0x10f8,local_64,unaff_SS);
        if (iVar5 != 6) {
          return;
        }
        if (DAT_10f8_4eb6 != '\x01') {
          FUN_1000_1e96(1);
        }
        FUN_10b0_0000(uVar8);
        return;
      }
    }
    goto switchD_1000_01c6_caseD_3;
  }
  if (param_4 == 0x117) {
    if ((param_1 == 5) && (param_2 == 0)) {
      FUN_1028_0692(param_3);
      return;
    }
    if (param_1 != 6) {
      return;
    }
    if (param_2 != 0) {
      return;
    }
    FUN_1000_2406(param_3);
    return;
  }
  if (0x117 < param_4) {
    if (param_4 == 0x200) {
      if (DAT_10f8_0098 == 3) {
        iVar5 = GETDC();
        if (iVar5 == 0) {
          return;
        }
        FUN_10a0_1c4e((undefined2 *)&DAT_10f8_4ea4,iVar5);
        DAT_10f8_4ea4 = param_1;
        DAT_10f8_4ea6 = param_2;
        FUN_10a0_1c4e((undefined2 *)&DAT_10f8_4ea4,iVar5);
        RELEASEDC(0x10a0,iVar5);
        return;
      }
switchD_1000_01c6_caseD_3:
      DEFWINDOWPROC(unaff_CS,param_1,param_2,param_3,param_4);
      return;
    }
    if (((param_4 != 0x202) && (param_4 != 0x205)) || (DAT_10f8_0098 != 3))
    goto switchD_1000_01c6_caseD_3;
LAB_1000_0b47:
    uVar8 = 0;
LAB_1000_0b49:
    FUN_1000_1d32(uVar8);
    return;
  }
  if (param_4 == 0x100) {
    if (DAT_10f8_0098 != 3) {
switchD_1000_01c6_caseD_7:
      FUN_1000_2348();
      return;
    }
    iVar5 = 0;
    uVar8 = 0x1000;
    switch(param_3) {
    case 0x21:
    case 0x26:
      iVar5 = -1;
      unaff_CS = uVar8;
      break;
    case 0x22:
      iVar5 = 1;
      unaff_CS = uVar8;
      break;
    case 0x23:
    case 0x28:
      iVar5 = 1;
      unaff_CS = 0x1000;
      break;
    case 0x24:
      iVar5 = -1;
      unaff_CS = uVar8;
      break;
    case 0x25:
      unaff_CS = uVar8;
      break;
    case 0x27:
      unaff_CS = 0x1000;
    }
    uVar2 = GETASYNCKEYSTATE(unaff_CS,0x10);
    if ((uVar2 & 0x8000) != 0) {
      iVar5 = iVar5 * 10;
    }
    puVar7 = local_c;
    GETCURSORPOS(0x2cf0,puVar7);
    iVar5 = iVar5 + local_a;
    goto LAB_1000_0521;
  }
  if (param_4 == 0x102) {
    if (DAT_10f8_0098 != 3) goto switchD_1000_01c6_caseD_7;
    iVar6 = 0;
    local_6 = 0;
    uVar8 = 0x1038;
    uVar2 = FUN_1038_0000(param_3);
    if (uVar2 == 0x32) {
      iVar5 = -10;
      iVar6 = iVar5;
      goto LAB_1000_05ff;
    }
    if (0x32 < uVar2) goto switchD_1000_056e_default;
    cVar1 = (char)uVar2;
    if (cVar1 == '+') {
LAB_1000_05db:
      iVar5 = -10;
      goto LAB_1000_05ff;
    }
    uVar3 = (undefined1)(uVar2 >> 8);
    if ('+' < cVar1) {
      uVar8 = 0x1000;
      switch(CONCAT11(uVar3,cVar1 + -0x2c)) {
      case 0:
        iVar6 = 10;
        uVar8 = 0x1000;
        goto LAB_1000_05db;
      case 1:
        iVar6 = 10;
        goto LAB_1000_05b9;
      case 2:
        iVar5 = 10;
        iVar6 = iVar5;
        break;
      case 4:
        iVar6 = -10;
      case 3:
        iVar5 = 10;
        break;
      case 5:
        iVar6 = -10;
        goto LAB_1000_05b9;
      default:
        goto switchD_1000_056e_default;
      }
      goto LAB_1000_05ff;
    }
    uVar8 = 0x1000;
    switch(CONCAT11(uVar3,cVar1 + -1)) {
    case 1:
      iVar6 = 1;
    case 0:
      iVar5 = -1;
      break;
    case 2:
      iVar6 = 1;
      goto LAB_1000_05b9;
    case 3:
      iVar5 = 1;
      iVar6 = iVar5;
      break;
    case 5:
      iVar6 = -1;
    case 4:
      iVar5 = 1;
      break;
    case 6:
      iVar6 = -1;
LAB_1000_05b9:
      uVar8 = 0x1000;
      iVar5 = local_6;
      break;
    case 7:
      iVar5 = -1;
      iVar6 = iVar5;
      break;
    default:
switchD_1000_056e_default:
      if (param_3 != 0xd) {
        uVar8 = 1;
        goto LAB_1000_0b49;
      }
      goto LAB_1000_0b47;
    }
LAB_1000_05ff:
    GETCURSORPOS(uVar8,&local_10);
    puVar7 = (undefined1 *)(iVar6 + local_10);
    iVar5 = iVar5 + local_e;
LAB_1000_0521:
    SETCURSORPOS(0x2cf0,iVar5,puVar7);
    return;
  }
  if (param_4 != 0x111) goto switchD_1000_01c6_caseD_3;
  uVar8 = 0x1000;
  DAT_10f8_01ca = uVar2;
  switch(param_3) {
  case 0x65:
    uVar8 = 0x3e;
    goto LAB_1000_0ab1;
  case 0x66:
    SENDMESSAGE(0x1000,0,0,0,0x10);
    break;
  case 0x67:
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10f8_3d28,0);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 == 0) break;
    uVar8 = 0x12f;
    goto LAB_1000_074c;
  case 0x68:
    uVar8 = 0x33;
    goto LAB_1000_0ab1;
  case 0x6a:
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10f8_3d28,0x269a);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 != 0) {
      DIALOGBOX(0x2cf0,lVar9,DAT_10f8_4eae,0x13a,0);
      FREEPROCINSTANCE(0x2cf0,(int)lVar9);
    }
    iVar5 = DAT_10f8_0830;
    if (DAT_10f8_032c != 0x29) break;
    DAT_10f8_032c = 0;
    DAT_10f8_0830 = -1;
    goto LAB_1000_07c6;
  case 0x74:
    FUN_10b0_0ba6();
    INVALIDATERECT(0x10b0,1,0,0,DAT_10f8_4bea);
    break;
  case 0x75:
    if (DAT_10f8_4eb6 == '\x01') {
      FUN_1060_0000(local_64,0x3a7);
      uVar8 = 0x2cf0;
      iVar5 = MESSAGEBOX(0x1060,0x14,0xb8,0x10f8,local_64,unaff_SS);
      if (iVar5 != 6) break;
      DAT_10f8_4d8e._0_1_ = 0;
      FUN_1000_1e96(4);
      FUN_1000_1e96(7);
    }
    lVar9 = MAKEPROCINSTANCE(uVar8,DAT_10f8_3d28,0x14d2);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 != 0) {
      iVar5 = DIALOGBOX(0x2cf0,lVar9,DAT_10f8_4eae,0x134,0);
      if (iVar5 == -1) {
        SENDMESSAGE(0x2cf0,0,0,0,0x10);
      }
      FREEPROCINSTANCE(0x2cf0,(int)lVar9);
    }
    DAT_10f8_48c2 = 0;
    break;
  case 0x77:
  case 0x78:
  case 0x79:
  case 0x7a:
  case 0x7b:
  case 0x7c:
  case 0x7d:
  case 0x7e:
  case 0x7f:
  case 0x80:
  case 0x81:
  case 0x82:
  case 0x83:
  case 0x84:
  case 0x85:
  case 0x86:
  case 0x87:
  case 0x88:
  case 0x89:
  case 0x8a:
  case 0x8b:
  case 0x8c:
  case 0x8d:
  case 0x8e:
  case 0x8f:
  case 0x90:
    FUN_1068_1522(*(undefined2 *)(param_3 * 2 + 0x406a));
    break;
  case 0x95:
  case 0x96:
  case 0x97:
  case 0x98:
  case 0x99:
  case 0x9a:
  case 0x9b:
  case 0x9c:
  case 0x9d:
  case 0x9e:
    iVar5 = *(int *)(param_3 * 2 + 0x6f2);
    if (iVar5 == -1) break;
LAB_1000_07c6:
    FUN_10a8_00e4(iVar5);
    break;
  case 0xa2:
    uVar8 = 9;
    goto LAB_1000_0ab1;
  case 0xa3:
    uVar8 = 10;
    goto LAB_1000_0ab1;
  case 0xa4:
    uVar8 = 0x2a;
    goto LAB_1000_0ab1;
  case 0xa5:
    uVar8 = 0x1c;
    goto LAB_1000_0ab1;
  case 0xa6:
    uVar8 = 0x19;
    goto LAB_1000_0ab1;
  case 0xa8:
    uVar8 = 0x100;
    goto LAB_1000_08d3;
  case 0xa9:
    uVar8 = 0x101;
    goto LAB_1000_08d3;
  case 0xaa:
    FUN_1008_29e6();
    break;
  case 0xad:
    uVar8 = 0x38;
    goto LAB_1000_0ab1;
  case 0xae:
    uVar8 = 0x37;
    goto LAB_1000_0ab1;
  case 0xaf:
    FUN_1000_1ab8(-2 - (DAT_10f8_4134 * 5 - DAT_10f8_412a),(uint)(DAT_10f8_4128 * 3) >> 2);
    break;
  case 0xb0:
  case 0xbd:
    DAT_10f8_4ea4 = DAT_10f8_4138;
    DAT_10f8_4ea6 = DAT_10f8_413a;
    uVar8 = DAT_10f8_4cc0;
    CLIENTTOSCREEN(0x1000,(undefined2 *)&DAT_10f8_4ea4,0x10f8);
    SETCURSORPOS(0x2cf0,DAT_10f8_4ea6,DAT_10f8_4ea4,uVar8);
    FUN_1000_1cb4(param_3 == 0xb0);
    break;
  case 0xb1:
    uVar8 = 0x34;
    goto LAB_1000_0ab1;
  case 0xb2:
    DAT_10f8_01ca = 1;
    FUN_1028_0000();
    DAT_10f8_01ca = uVar2;
    break;
  case 0xb3:
    uVar12 = 3;
    goto LAB_1000_0981;
  case 0xb4:
    uVar12 = 4;
LAB_1000_0981:
    uVar8 = 0;
    goto LAB_1000_08d6;
  case 0xb6:
    FUN_1068_1b7c();
    break;
  case 0xb8:
    uVar8 = 0x3a;
    goto LAB_1000_0ab1;
  case 0xb9:
    uVar8 = 0x3b;
    goto LAB_1000_0ab1;
  case 0xba:
    uVar8 = 0x102;
    goto LAB_1000_08d3;
  case 0xbb:
    FUN_1028_143a();
    break;
  case 0xbc:
    FUN_1030_1b90();
    break;
  case 0xbe:
    uVar8 = 0x103;
    goto LAB_1000_08d3;
  case 0xbf:
    uVar8 = 0x104;
    goto LAB_1000_08d3;
  case 0xc1:
    GETMENU(0x1000,DAT_10f8_4cc0);
    CHECKMENUITEM(0x2cf0,-(DAT_10f8_01ca == 0) & 8,param_3);
    DAT_10f8_01ca = (uint)(DAT_10f8_01ca == 0);
    break;
  case 0xc4:
    FUN_1018_0f7a();
    break;
  case 0xc5:
    uVar8 = 0x36;
    goto LAB_1000_0ab1;
  case 0xc6:
    uVar8 = 0xc;
    goto LAB_1000_0ab1;
  case 199:
    uVar8 = 0x17;
    goto LAB_1000_0ab1;
  case 200:
    FUN_1088_2134();
    break;
  case 0xcb:
    uVar8 = 0x107;
    goto LAB_1000_08d3;
  case 0xcd:
    uVar8 = 0x3d;
    goto LAB_1000_0ab1;
  case 0xce:
    uVar8 = 0x108;
    goto LAB_1000_08d3;
  case 0xcf:
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10f8_3d28,0x2930);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 == 0) break;
    uVar8 = 0x13d;
    goto LAB_1000_074c;
  case 0xd1:
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10f8_3d28,0x27ca);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 == 0) break;
    uVar8 = 0x13b;
    goto LAB_1000_074c;
  case 0xd2:
    uVar8 = 0x10c;
LAB_1000_08d3:
    uVar12 = 1;
LAB_1000_08d6:
    FUN_1000_1dbe(uVar8,0,uVar12);
    break;
  case 0xd3:
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10f8_3d28,0x2a40);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 == 0) break;
    uVar8 = 0x13e;
LAB_1000_074c:
    local_6 = (int)((ulong)lVar9 >> 0x10);
    DIALOGBOX(0x2cf0,lVar9,DAT_10f8_4eae,uVar8,0);
    FREEPROCINSTANCE(0x2cf0,(int)lVar9);
    break;
  case 0xd5:
    uVar8 = 0x50;
LAB_1000_0ab1:
    FUN_1038_04a4(uVar8);
  }
  iVar5 = DAT_10f8_032c;
  if (DAT_10f8_032c != 0) {
    DAT_10f8_032c = 0;
    FUN_1038_04a4(iVar5);
  }
  return;
}


