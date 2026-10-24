// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1018:14e8; signature and types are provisional.
// Calls: [USER::DESTROYICON, USER::CHECKRADIOBUTTON, USER::CHECKDLGBUTTON, USER::GETDLGITEM, USER::GETWINDOWTEXT, USER::SETSCROLLRANGE, USER::LOADICON, FUN_1038_0000, FUN_1008_3168, USER::MESSAGEBEEP, USER::SETWINDOWTEXT, FUN_1038_07d4, USER::SETDLGITEMTEXT, USER::MESSAGEBOX, USER::SENDDLGITEMMESSAGE, USER::GETWINDOWWORD, USER::SETSCROLLPOS, FUN_1000_1e7a, FUN_1018_0e2c, USER::ENDDIALOG, FUN_1070_1bbe, FUN_1000_1da2]
// Callers: []

/* WARNING: Type propagation algorithm not settling */
/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

undefined2 __stdcall16far
CREATECHARDLGPROC(int param_1,int param_2,uint param_3,int param_4,undefined2 param_5)

{
  byte *pbVar1;
  undefined1 *puVar2;
  char *pcVar3;
  byte *pbVar4;
  char cVar5;
  int iVar6;
  undefined2 uVar7;
  int iVar8;
  uint uVar9;
  char *pcVar10;
  uint uVar11;
  int unaff_BP;
  undefined1 *puVar12;
  char *pcVar13;
  byte *pbVar14;
  byte *pbVar15;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  bool bVar16;
  bool bVar17;
  undefined2 uVar18;
  undefined2 uVar19;
  undefined2 uVar20;
  byte local_a8 [2];
  byte *pbStack_a6;
  byte local_58 [80];
  undefined2 local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_4 != 0x110) {
    if (param_4 != 0x111) {
      if (param_4 != 0x115) {
        return 0;
      }
      local_6 = param_2;
      iVar8 = GETWINDOWWORD(unaff_CS,0xfff4);
      if (param_3 == 0) {
        param_1 = 1;
      }
      else if (param_3 == 1) {
        param_1 = -1;
      }
      else if (param_3 == 2) {
        param_1 = 5;
      }
      else if (param_3 == 3) {
        param_1 = -5;
      }
      else if (param_3 == 4) {
        param_1 = (100 - *(char *)((int)(undefined2 *)&DAT_10d8_4cf6 + iVar8 + 1)) - param_1;
      }
      else {
        param_1 = 0;
      }
      if (param_1 == 0) {
        return 0;
      }
      if (param_1 < 1) {
        if (param_1 < 0) {
          if (100 < (uint)(DAT_10d8_3d76 - param_1)) {
            param_1 = DAT_10d8_3d76 + -100;
          }
          if (*(char *)((int)(undefined2 *)&DAT_10d8_4cf6 + iVar8 + 1) + param_1 < 0x14) {
            cVar5 = *(char *)((int)(undefined2 *)&DAT_10d8_4cf6 + iVar8 + 1);
            param_1 = 0x14;
            goto LAB_1018_1b3d;
          }
        }
      }
      else {
        if (DAT_10d8_3d76 < param_1) {
          param_1 = DAT_10d8_3d76;
        }
        if (0x48 < *(char *)((int)(undefined2 *)&DAT_10d8_4cf6 + iVar8 + 1) + param_1) {
          cVar5 = *(char *)((int)(undefined2 *)&DAT_10d8_4cf6 + iVar8 + 1);
          param_1 = 0x48;
LAB_1018_1b3d:
          param_1 = param_1 - cVar5;
        }
      }
      if (param_1 == 0) {
        MESSAGEBEEP(0x32f0,0,param_2);
        return 1;
      }
      pcVar3 = (char *)((int)(undefined2 *)&DAT_10d8_4cf6 + iVar8 + 1);
      *pcVar3 = *pcVar3 + (char)param_1;
      SETSCROLLPOS(0x32f0,1,-(*(char *)((int)(undefined2 *)&DAT_10d8_4cf6 + iVar8 + 1) + -100),2);
      SENDDLGITEMMESSAGE(0x32f0,0,0,(int)*(char *)((int)(undefined2 *)&DAT_10d8_4cf6 + iVar8 + 1),
                         0x400,iVar8 + -0x5d);
      uVar20 = 0xe3;
      uVar19 = 0x400;
      param_1 = DAT_10d8_3d76 - param_1;
      DAT_10d8_3d76 = param_1;
      goto LAB_1018_1b9d;
    }
    if (param_3 == 0xde) {
LAB_1018_1972:
      iVar8 = SENDDLGITEMMESSAGE(unaff_CS,0,0,0,0x400,0xe0);
      uVar19 = DAT_10d8_3d38;
      if (iVar8 != 0) {
        GETDLGITEM(0x32f0,0xe1);
        GETWINDOWTEXT(0x32f0,0x50,local_a8);
        if (local_a8[0] == 0) {
          return 1;
        }
        pcVar13 = (char *)&DAT_10d8_4294;
        pbVar15 = local_a8;
        uVar9 = 0xffff;
        iVar8 = 0;
        do {
          if (uVar9 == 0) break;
          uVar9 = uVar9 - 1;
          pcVar3 = pcVar13;
          pcVar13 = pcVar13 + 1;
        } while (*pcVar3 != '\0');
        pcVar10 = (char *)~uVar9;
        bVar16 = pcVar13 < pcVar10;
        pbVar14 = (byte *)(pcVar13 + -(int)pcVar10);
        bVar17 = pbVar14 == (byte *)0x0;
        do {
          if (pcVar10 == (char *)0x0) break;
          pcVar10 = pcVar10 + -1;
          pbVar4 = pbVar14;
          pbVar14 = pbVar14 + 1;
          pbVar1 = pbVar15;
          pbVar15 = pbVar15 + 1;
          bVar16 = *pbVar1 < *pbVar4;
          bVar17 = *pbVar1 == *pbVar4;
        } while (bVar17);
        if (!bVar17) {
          iVar8 = (1 - (uint)bVar16) - (uint)(bVar16 != 0);
        }
        if (iVar8 != 0) {
          local_6 = FUN_1018_0e2c(0,local_a8);
          if (local_6 != 0) {
            if ((DAT_10d8_4294 != '\0') && (DAT_10d8_4e2a != 0)) {
              DESTROYICON(0x32f0,DAT_10d8_4e2a);
            }
            pbVar15 = local_a8;
            uVar9 = 0xffff;
            do {
              if (uVar9 == 0) break;
              uVar9 = uVar9 - 1;
              pbVar1 = pbVar15;
              pbVar15 = pbVar15 + 1;
            } while (*pbVar1 != 0);
            uVar9 = ~uVar9;
            pbVar15 = pbVar15 + -uVar9;
            pbVar14 = (byte *)&DAT_10d8_4294;
            for (uVar11 = uVar9 >> 1; uVar11 != 0; uVar11 = uVar11 - 1) {
              pbVar4 = pbVar14;
              pbVar14 = pbVar14 + 2;
              pbVar1 = pbVar15;
              pbVar15 = pbVar15 + 2;
              *(undefined2 *)pbVar4 = *(undefined2 *)pbVar1;
            }
            for (uVar9 = (uint)((uVar9 & 1) != 0); uVar9 != 0; uVar9 = uVar9 - 1) {
              pbVar4 = pbVar14;
              pbVar14 = pbVar14 + 1;
              pbVar1 = pbVar15;
              pbVar15 = pbVar15 + 1;
              *pbVar4 = *pbVar1;
            }
            DAT_10d8_4e2a = local_6;
          }
        }
        if ((DAT_10d8_4fcf & 2) != 0) {
          uVar20 = 0xdd;
          uVar19 = 0x400;
          param_1 = DAT_10d8_4e2a;
          goto LAB_1018_1b9d;
        }
        uVar19 = 0xdd;
        iVar8 = DAT_10d8_4e2a;
        goto LAB_1018_1966;
      }
    }
    else {
      if (0xde < param_3) {
        if (param_3 != 0xe0) {
          if (param_3 == 0x419) {
            FUN_1000_1da2(0x105,0,1);
            return 1;
          }
          if (0x47 < param_3 - 0x419) {
            if (param_3 - 0x461 < 3 || param_3 == 0x464) {
              DAT_10d8_4d66 = param_3 - 0x461;
              return 1;
            }
            return 0;
          }
          return 0;
        }
        goto LAB_1018_1972;
      }
      if (param_3 == 1) {
        if (DAT_10d8_3d76 == 0) {
          DAT_10d8_4e72 = _DAT_10d8_4df2;
          DAT_10d8_4e74 = _DAT_10d8_4df4;
        }
        else {
          iVar8 = MESSAGEBOX(unaff_CS,4,0x1d9,0x10d8,0x1ea,0x10d8);
          if (iVar8 != 6) {
            return 1;
          }
        }
        GETDLGITEM();
        GETWINDOWTEXT();
        pbStack_a6 = (byte *)0x0;
        local_a8[0] = 0;
        local_a8[1] = 0;
        DAT_10d8_4e29 = SENDDLGITEMMESSAGE(0x32f0);
        if (DAT_10d8_4e29 == '\0') {
LAB_1018_186f:
          DAT_10d8_4294 = '\0';
        }
        else {
          pbStack_a6 = (byte *)0x17ec;
          GETDLGITEM();
          pbStack_a6 = local_58;
          local_a8[0] = 0x50;
          local_a8[1] = 0;
          GETWINDOWTEXT();
          if (local_58[0] == 0) {
LAB_1018_186a:
            DAT_10d8_4e29 = '\0';
            goto LAB_1018_186f;
          }
          pcVar13 = (char *)&DAT_10d8_4294;
          pbVar15 = local_58;
          uVar9 = 0xffff;
          iVar8 = 0;
          do {
            if (uVar9 == 0) break;
            uVar9 = uVar9 - 1;
            pcVar3 = pcVar13;
            pcVar13 = pcVar13 + 1;
          } while (*pcVar3 != '\0');
          pcVar10 = (char *)~uVar9;
          bVar16 = pcVar13 < pcVar10;
          pbVar14 = (byte *)(pcVar13 + -(int)pcVar10);
          bVar17 = pbVar14 == (byte *)0x0;
          do {
            if (pcVar10 == (char *)0x0) break;
            pcVar10 = pcVar10 + -1;
            pbVar4 = pbVar14;
            pbVar14 = pbVar14 + 1;
            pbVar1 = pbVar15;
            pbVar15 = pbVar15 + 1;
            bVar16 = *pbVar1 < *pbVar4;
            bVar17 = *pbVar1 == *pbVar4;
          } while (bVar17);
          if (!bVar17) {
            iVar8 = (1 - (uint)bVar16) - (uint)(bVar16 != 0);
          }
          if (iVar8 != 0) {
            if ((DAT_10d8_4294 != '\0') && (DAT_10d8_4e2a != 0)) {
              DESTROYICON(0x32f0,DAT_10d8_4e2a);
            }
            DAT_10d8_4e2a = FUN_1018_0e2c(0,local_58);
            if (DAT_10d8_4e2a == 0) goto LAB_1018_186a;
            pbVar15 = local_58;
            uVar9 = 0xffff;
            do {
              if (uVar9 == 0) break;
              uVar9 = uVar9 - 1;
              pbVar1 = pbVar15;
              pbVar15 = pbVar15 + 1;
            } while (*pbVar1 != 0);
            uVar9 = ~uVar9;
            pbVar15 = pbVar15 + -uVar9;
            pbVar14 = (byte *)&DAT_10d8_4294;
            for (uVar11 = uVar9 >> 1; uVar11 != 0; uVar11 = uVar11 - 1) {
              pbVar4 = pbVar14;
              pbVar14 = pbVar14 + 2;
              pbVar1 = pbVar15;
              pbVar15 = pbVar15 + 2;
              *(undefined2 *)pbVar4 = *(undefined2 *)pbVar1;
            }
            for (uVar9 = (uint)((uVar9 & 1) != 0); uVar9 != 0; uVar9 = uVar9 - 1) {
              pbVar4 = pbVar14;
              pbVar14 = pbVar14 + 1;
              pbVar1 = pbVar15;
              pbVar15 = pbVar15 + 1;
              *pbVar4 = *pbVar1;
            }
          }
        }
        if (DAT_10d8_4e29 == '\0') {
          DAT_10d8_4e2a = LOADICON(0x32f0,0x144 - (uint)(DAT_10d8_4e28 == '\0'),0);
        }
        iVar8 = FUN_1008_3168(param_5);
        if (iVar8 != 0) {
          FUN_1038_0000();
          FUN_1038_07d4(0,0,0);
          FUN_1000_1e7a(1);
          ENDDIALOG(0x1000,1);
          FUN_1070_1bbe(1,1,DAT_10d8_4fc6);
          return 1;
        }
        unaff_CS = 0x32f0;
        MESSAGEBOX(0x1008,0x10,0xb8,0x10d8,0x217,0x10d8);
        uVar19 = 0xffff;
LAB_1018_18f3:
        ENDDIALOG(unaff_CS,uVar19);
        return 1;
      }
      if (param_3 == 2) {
        uVar19 = 0;
        goto LAB_1018_18f3;
      }
      if (param_3 - 2 < 0xb3) {
        return 0;
      }
      if (param_3 != 0xb5 && param_3 != 0xb6) {
        return 0;
      }
      CHECKRADIOBUTTON(unaff_CS,param_3,0xb6,0xb5);
      DAT_10d8_4e28 = param_3 != 0xb5;
      iVar8 = SENDDLGITEMMESSAGE(0x32f0,0,0,0,0x400,0xe0);
      uVar19 = DAT_10d8_3d38;
      if (iVar8 != 0) {
        return 1;
      }
    }
    DAT_10d8_3d38 = uVar19;
    if ((DAT_10d8_4fcf & 2) != 0) {
      uVar20 = 0x400;
      param_1 = LOADICON(0x32f0,0x144 - (uint)(DAT_10d8_4e28 == '\0'),0);
LAB_1018_1b9d:
      SENDDLGITEMMESSAGE(0x32f0,0,0,param_1,uVar19,uVar20);
      return 1;
    }
    iVar8 = LOADICON(0x32f0,0x144 - (uint)(DAT_10d8_4e28 == '\0'),0);
LAB_1018_1966:
    SETDLGITEMTEXT(0x32f0,iVar8,0,uVar19);
    return 1;
  }
  if (DAT_10d8_4e74 == 0 && DAT_10d8_4e72 == 0) {
    puVar12 = (undefined1 *)&DAT_10d8_4df2;
    for (iVar8 = 4; iVar8 != 0; iVar8 = iVar8 + -1) {
      puVar2 = puVar12;
      puVar12 = puVar12 + 1;
      *puVar2 = 0x2d;
    }
    local_8 = 0x32;
  }
  else {
    _DAT_10d8_4df2 = DAT_10d8_4e72;
    _DAT_10d8_4df4 = DAT_10d8_4e74;
    local_8 = 0;
  }
  iVar8 = 0;
  do {
    SENDDLGITEMMESSAGE(unaff_CS,0,0,(int)(char)((undefined1 *)&DAT_10d8_4df2)[iVar8],0x400,
                       iVar8 + 0x9e);
    SENDDLGITEMMESSAGE(0x32f0,100,0,7,0x401,iVar8 + 0x9e);
    iVar6 = GETDLGITEM(0x32f0,iVar8 + 0xfb);
    if (iVar6 != 0) {
      SETSCROLLRANGE(0x32f0,0,100,0,2);
      SETSCROLLPOS(0x32f0,1,0x37,2);
    }
    uVar19 = local_8;
    unaff_CS = 0x32f0;
    iVar8 = iVar8 + 1;
  } while (iVar8 < 4);
  uVar18 = param_5;
  SENDDLGITEMMESSAGE(0x32f0,0,0,local_8,0x400,0xe3);
  uVar20 = param_5;
  SENDDLGITEMMESSAGE(0x32f0,100,0,0,0x401,0xe3);
  DAT_10d8_3d76 = uVar19;
  uVar19 = param_5;
  uVar7 = GETDLGITEM(0x32f0,0x97);
  SETWINDOWTEXT(0x32f0,(undefined1 *)&DAT_10d8_41a0,0x10d8,uVar7,uVar19,uVar20,uVar18);
  uVar19 = param_5;
  CHECKRADIOBUTTON(0x32f0,0xb6 - (uint)(DAT_10d8_4e28 == '\0'),0xb6,0xb5);
  if (DAT_10d8_4e29 == '\0') {
LAB_1018_168d:
    if ((DAT_10d8_4fcf & 2) == 0) {
      uVar19 = DAT_10d8_3d38;
      iVar8 = LOADICON(0x32f0,0x144 - (uint)(DAT_10d8_4e28 == '\0'),0);
LAB_1018_16fe:
      SETDLGITEMTEXT(0x32f0,iVar8,0,uVar19);
      goto LAB_1018_1707;
    }
    uVar20 = 0x400;
    uVar19 = DAT_10d8_3d38;
    iVar8 = LOADICON(0x32f0,0x144 - (uint)(DAT_10d8_4e28 == '\0'),0);
  }
  else {
    uVar18 = param_5;
    CHECKDLGBUTTON(0x32f0,DAT_10d8_4e29,0xe0);
    uVar20 = param_5;
    uVar7 = GETDLGITEM(0x32f0,0xe1);
    SETWINDOWTEXT(0x32f0,(undefined1 *)&DAT_10d8_4294,0x10d8,uVar7,uVar20,uVar18,uVar19);
    if ((DAT_10d8_4e2a == 0) &&
       (DAT_10d8_4e2a = FUN_1018_0e2c(0,(undefined1 *)&DAT_10d8_4294), DAT_10d8_4e2a == 0)) {
      DAT_10d8_4e29 = '\0';
      uVar19 = param_5;
      CHECKDLGBUTTON(0x32f0,0,0xe0);
      DAT_10d8_4294 = '\0';
      uVar20 = GETDLGITEM(0x32f0,0xe1);
      SETWINDOWTEXT(0x32f0,(undefined1 *)&DAT_10d8_4294,0x10d8,uVar20,param_5,uVar19);
      goto LAB_1018_168d;
    }
    if ((DAT_10d8_4fcf & 2) == 0) {
      uVar19 = 0xdd;
      iVar8 = DAT_10d8_4e2a;
      goto LAB_1018_16fe;
    }
    uVar20 = 0xdd;
    uVar19 = 0x400;
    iVar8 = DAT_10d8_4e2a;
  }
  SENDDLGITEMMESSAGE(0x32f0,0,0,iVar8,uVar19,uVar20);
LAB_1018_1707:
  DAT_10d8_4d66 = 1;
  CHECKRADIOBUTTON(0x32f0,0x462,0x464,0x461);
  return 1;
}


