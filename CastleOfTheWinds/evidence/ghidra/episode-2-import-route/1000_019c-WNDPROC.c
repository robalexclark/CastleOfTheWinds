// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:019c; signature and types are provisional.
// Calls: [KERNEL::FREEPROCINSTANCE, FUN_10c0_0f7a, FUN_10d0_066c, FUN_1010_0846, FUN_1020_04a4, USER::GETCURSORPOS, FUN_1008_29e6, FUN_1020_0000, FUN_1050_1b92, KERNEL::GLOBALCOMPACT, USER::GETDC, USER::RELEASEDC, USER::CHECKMENUITEM, FUN_1018_1bba, FUN_10d0_1414, FUN_1000_1da2, USER::SENDMESSAGE, FUN_1048_0000, USER::DEFWINDOWPROC, USER::GETASYNCKEYSTATE, FUN_1098_2df2, USER::GETSYSTEMMETRICS, FUN_10c8_0958, USER::MOVEWINDOW, USER::DESTROYWINDOW, FUN_1090_00e4, FUN_1000_23de, FUN_1040_0394, FUN_1088_2172, FUN_1098_0ba6, FUN_1000_1d16, USER::GETMENU, FUN_1098_0000, FUN_1008_1d4c, USER::DIALOGBOX, USER::POSTQUITMESSAGE, USER::SETCURSORPOS, FUN_1000_2320, FUN_1000_1e7a, FUN_1000_1a9c, USER::INVALIDATERECT, FUN_10d0_0000, FUN_1070_21e2, FUN_1088_1ca0, FUN_1000_1c98, USER::SETCURSOR, FUN_1008_0af0, USER::MESSAGEBOX, USER::CLIENTTOSCREEN, FUN_1050_1538, FUN_1098_225a, KERNEL::MAKEPROCINSTANCE, FUN_1000_238c]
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
  
  uVar2 = DAT_10d8_0786;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_4 == 0x1c) {
    return;
  }
  if (param_4 < 0x1d) {
    unaff_CS = 0x1000;
    uVar8 = 0x1000;
    switch(param_4) {
    case 1:
      DAT_10d8_4dc6 = param_5;
      FUN_1010_0846(&local_14);
      FUN_1040_0394(local_14,local_12);
      DAT_10d8_4fc4 = DAT_10d8_3d82;
      SETCURSOR(0x1040,DAT_10d8_3d82);
      uVar13 = 0x1018;
      uVar12 = 0xf2;
      uVar8 = DAT_10d8_3d38;
      lVar9 = MAKEPROCINSTANCE(0x32f0,DAT_10d8_3d38,0xf2);
      uVar11 = (undefined2)((ulong)lVar9 >> 0x10);
      local_6 = uVar11;
      if (lVar9 != 0) {
        uVar12 = DAT_10d8_3d38;
        DIALOGBOX(0x32f0,lVar9,param_5,0x130,0);
        FREEPROCINSTANCE(0x32f0,(int)lVar9);
        uVar8 = uVar11;
      }
      uVar11 = 0;
      uVar10 = GLOBALCOMPACT(0x32f0,0);
      if (uVar10 < 0x4b000) {
        DAT_10d8_4d74 = 1;
      }
      DAT_10d8_423c = GETSYSTEMMETRICS(0x32f0,0x13,uVar11,uVar8,uVar12,uVar13);
      return;
    case 2:
      if (DAT_10d8_009a != 0) {
        FUN_1000_1da2(0,0,2);
      }
      FUN_1098_225a();
      FUN_1098_2df2();
      iVar5 = 0x1098;
      FUN_1088_2172();
      if (DAT_10d8_4e8e != 0) {
        iVar5 = DAT_10d8_4e8e;
        DESTROYWINDOW(0x1088,DAT_10d8_4e8e);
      }
      FUN_1008_1d4c(iVar5);
      FUN_1008_0af0();
      POSTQUITMESSAGE(0x1008,0);
      return;
    case 5:
      FUN_1000_238c(param_3 == 1);
      DAT_10d8_422e = param_1;
      DAT_10d8_4230 = param_2;
      FUN_1000_1a9c(param_2 + DAT_10d8_423a * -5 + -2,(uint)(param_1 * 3) >> 2);
      iVar5 = 0;
      if (0 < DAT_10d8_4dc2) {
        puVar4 = (undefined2 *)&DAT_10d8_4c66;
        do {
          unaff_CS = 0x10c8;
          FUN_10c8_0958(*puVar4);
          puVar4 = (undefined2 *)((int)puVar4 + 0x11);
          iVar5 = iVar5 + 1;
        } while (iVar5 < DAT_10d8_4dc2);
      }
      uVar8 = unaff_CS;
      if (DAT_10d8_3d8a != 0) {
        uVar8 = 0x32f0;
        MOVEWINDOW(unaff_CS,1,DAT_10d8_4230,DAT_10d8_422e,0,0);
      }
      if (DAT_10d8_4e8e == 0) {
        return;
      }
      MOVEWINDOW(uVar8,1,DAT_10d8_4230,DAT_10d8_422e,0,0);
      return;
    case 7:
      goto switchD_1000_01c6_caseD_7;
    case 0x10:
      if ((((DAT_10d8_4fce == '\x01') || (DAT_10d8_4fce == '\x02')) ||
          (unaff_CS = uVar8, DAT_10d8_4fce == '\x03')) &&
         ((DAT_10d8_3d0a != DAT_10d8_0752 || (unaff_CS = uVar8, DAT_10d8_3d0c != DAT_10d8_0754)))) {
        FUN_1048_0000(local_64,0x293);
        unaff_CS = 0x32f0;
        uVar8 = DAT_10d8_4dc6;
        iVar5 = MESSAGEBOX(0x1048,0x13,0xb8,0x10d8,local_64,unaff_SS);
        if (iVar5 == 6) {
          if (DAT_10d8_4fce != '\x01') {
            FUN_1000_1e7a(1);
          }
          unaff_CS = 0x1098;
          iVar5 = FUN_1098_0000(uVar8);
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
      if ((((DAT_10d8_4fce == '\x01') || (DAT_10d8_4fce == '\x02')) || (DAT_10d8_4fce == '\x03')) &&
         ((DAT_10d8_3d0a != DAT_10d8_0752 || (unaff_CS = uVar8, DAT_10d8_3d0c != DAT_10d8_0754)))) {
        FUN_1048_0000(local_64,0x293);
        uVar8 = DAT_10d8_4dc6;
        iVar5 = MESSAGEBOX(0x1048,0x13,0xb8,0x10d8,local_64,unaff_SS);
        if (iVar5 != 6) {
          return;
        }
        if (DAT_10d8_4fce != '\x01') {
          FUN_1000_1e7a(1);
        }
        FUN_1098_0000(uVar8);
        return;
      }
    }
    goto switchD_1000_01c6_caseD_3;
  }
  if (param_4 == 0x117) {
    if ((param_1 == 5) && (param_2 == 0)) {
      FUN_10d0_066c(param_3);
      return;
    }
    if (param_1 != 6) {
      return;
    }
    if (param_2 != 0) {
      return;
    }
    FUN_1000_23de(param_3);
    return;
  }
  if (0x117 < param_4) {
    if (param_4 == 0x200) {
      if (DAT_10d8_0098 == 3) {
        iVar5 = GETDC();
        if (iVar5 == 0) {
          return;
        }
        FUN_1088_1ca0((undefined2 *)&DAT_10d8_4fbc,iVar5);
        DAT_10d8_4fbc = param_1;
        DAT_10d8_4fbe = param_2;
        FUN_1088_1ca0((undefined2 *)&DAT_10d8_4fbc,iVar5);
        RELEASEDC(0x1088,iVar5);
        return;
      }
switchD_1000_01c6_caseD_3:
      DEFWINDOWPROC(unaff_CS,param_1,param_2,param_3,param_4);
      return;
    }
    if (((param_4 != 0x202) && (param_4 != 0x205)) || (DAT_10d8_0098 != 3))
    goto switchD_1000_01c6_caseD_3;
LAB_1000_0b47:
    uVar8 = 0;
LAB_1000_0b49:
    FUN_1000_1d16(uVar8);
    return;
  }
  if (param_4 == 0x100) {
    if (DAT_10d8_0098 != 3) {
switchD_1000_01c6_caseD_7:
      FUN_1000_2320();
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
    GETCURSORPOS(0x32f0,puVar7);
    iVar5 = iVar5 + local_a;
    goto LAB_1000_0521;
  }
  if (param_4 == 0x102) {
    if (DAT_10d8_0098 != 3) goto switchD_1000_01c6_caseD_7;
    iVar6 = 0;
    local_6 = 0;
    uVar8 = 0x1020;
    uVar2 = FUN_1020_0000(param_3);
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
    SETCURSORPOS(0x32f0,iVar5,puVar7);
    return;
  }
  if (param_4 != 0x111) goto switchD_1000_01c6_caseD_3;
  uVar8 = 0x1000;
  DAT_10d8_0786 = uVar2;
  switch(param_3) {
  case 0x65:
    uVar8 = 0x3e;
    goto LAB_1000_0ab1;
  case 0x66:
    SENDMESSAGE(0x1000,0,0,0,0x10);
    break;
  case 0x67:
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10d8_3d38,0);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 == 0) break;
    uVar8 = 0x12f;
    goto LAB_1000_074c;
  case 0x68:
    uVar8 = 0x33;
    goto LAB_1000_0ab1;
  case 0x6a:
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10d8_3d38,0x26c4);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 != 0) {
      DIALOGBOX(0x32f0,lVar9,DAT_10d8_4fc6,0x13a,0);
      FREEPROCINSTANCE(0x32f0,(int)lVar9);
    }
    iVar5 = DAT_10d8_074e;
    if (DAT_10d8_023a != 0x29) break;
    DAT_10d8_023a = 0;
    DAT_10d8_074e = -1;
    goto LAB_1000_07c6;
  case 0x74:
    FUN_1098_0ba6();
    INVALIDATERECT(0x1098,1,0,0,DAT_10d8_4cf0);
    break;
  case 0x75:
    if (DAT_10d8_4fce == '\x01') {
      FUN_1048_0000(local_64,0x3a7);
      uVar8 = 0x32f0;
      iVar5 = MESSAGEBOX(0x1048,0x14,0xb8,0x10d8,local_64,unaff_SS);
      if (iVar5 != 6) break;
      DAT_10d8_4e94._0_1_ = 0;
      FUN_1000_1e7a(4);
      FUN_1000_1e7a(7);
    }
    lVar9 = MAKEPROCINSTANCE(uVar8,DAT_10d8_3d38,0x14e8);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 != 0) {
      iVar5 = DIALOGBOX(0x32f0,lVar9,DAT_10d8_4fc6,0x134,0);
      if (iVar5 == -1) {
        SENDMESSAGE(0x32f0,0,0,0,0x10);
      }
      FREEPROCINSTANCE(0x32f0,(int)lVar9);
    }
    DAT_10d8_49c8 = 0;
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
    FUN_1050_1538(*(undefined2 *)(param_3 * 2 + 0x4170));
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
    iVar5 = *(int *)(param_3 * 2 + 0x610);
    if (iVar5 == -1) break;
LAB_1000_07c6:
    FUN_1090_00e4(iVar5);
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
    FUN_1000_1a9c(-2 - (DAT_10d8_423a * 5 - DAT_10d8_4230),(uint)(DAT_10d8_422e * 3) >> 2);
    break;
  case 0xb0:
  case 0xbd:
    DAT_10d8_4fbc = DAT_10d8_423e;
    DAT_10d8_4fbe = DAT_10d8_4240;
    uVar8 = DAT_10d8_4dc6;
    CLIENTTOSCREEN(0x1000,(undefined2 *)&DAT_10d8_4fbc,0x10d8);
    SETCURSORPOS(0x32f0,DAT_10d8_4fbe,DAT_10d8_4fbc,uVar8);
    FUN_1000_1c98(param_3 == 0xb0);
    break;
  case 0xb1:
    uVar8 = 0x34;
    goto LAB_1000_0ab1;
  case 0xb2:
    DAT_10d8_0786 = 1;
    FUN_10d0_0000();
    DAT_10d8_0786 = uVar2;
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
    FUN_1050_1b92();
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
    FUN_10d0_1414();
    break;
  case 0xbc:
    FUN_1018_1bba();
    break;
  case 0xbe:
    uVar8 = 0x103;
    goto LAB_1000_08d3;
  case 0xbf:
    uVar8 = 0x104;
    goto LAB_1000_08d3;
  case 0xc1:
    GETMENU(0x1000,DAT_10d8_4dc6);
    CHECKMENUITEM(0x32f0,-(DAT_10d8_0786 == 0) & 8,param_3);
    DAT_10d8_0786 = (uint)(DAT_10d8_0786 == 0);
    break;
  case 0xc4:
    FUN_10c0_0f7a();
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
    FUN_1070_21e2();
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
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10d8_3d38,0x295a);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 == 0) break;
    uVar8 = 0x13d;
    goto LAB_1000_074c;
  case 0xd1:
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10d8_3d38,0x27f4);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 == 0) break;
    uVar8 = 0x13b;
    goto LAB_1000_074c;
  case 0xd2:
    uVar8 = 0x10c;
LAB_1000_08d3:
    uVar12 = 1;
LAB_1000_08d6:
    FUN_1000_1da2(uVar8,0,uVar12);
    break;
  case 0xd3:
    lVar9 = MAKEPROCINSTANCE(0x1000,DAT_10d8_3d38,0x2a6a);
    local_6 = (int)((ulong)lVar9 >> 0x10);
    if (lVar9 == 0) break;
    uVar8 = 0x13e;
LAB_1000_074c:
    local_6 = (int)((ulong)lVar9 >> 0x10);
    DIALOGBOX(0x32f0,lVar9,DAT_10d8_4fc6,uVar8,0);
    FREEPROCINSTANCE(0x32f0,(int)lVar9);
    break;
  case 0xd5:
    uVar8 = 0x50;
LAB_1000_0ab1:
    FUN_1020_04a4(uVar8);
  }
  iVar5 = DAT_10d8_023a;
  if (DAT_10d8_023a != 0) {
    DAT_10d8_023a = 0;
    FUN_1020_04a4(iVar5);
  }
  return;
}


