// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1030:14d2; signature and types are provisional.
// Calls: [FUN_1030_0e16, USER::GETWINDOWTEXT, USER::SETSCROLLPOS, USER::SETDLGITEMTEXT, USER::MESSAGEBEEP, USER::CHECKDLGBUTTON, USER::SETSCROLLRANGE, USER::SETWINDOWTEXT, USER::GETDLGITEM, FUN_1050_0494, USER::SENDDLGITEMMESSAGE, USER::DESTROYICON, FUN_1000_1dbe, USER::LOADICON, FUN_1000_1e96, USER::ENDDIALOG, USER::GETWINDOWWORD, USER::CHECKRADIOBUTTON, FUN_1050_0000, USER::MESSAGEBOX, FUN_1008_3168]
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
  uStack_4 = 0x10f8;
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
        param_1 = (100 - *(char *)((int)(undefined2 *)&DAT_10f8_4bf0 + iVar8 + 1)) - param_1;
      }
      else {
        param_1 = 0;
      }
      if (param_1 == 0) {
        return 0;
      }
      if (param_1 < 1) {
        if (param_1 < 0) {
          if (100 < (uint)(DAT_10f8_3d66 - param_1)) {
            param_1 = DAT_10f8_3d66 + -100;
          }
          if (*(char *)((int)(undefined2 *)&DAT_10f8_4bf0 + iVar8 + 1) + param_1 < 0x14) {
            cVar5 = *(char *)((int)(undefined2 *)&DAT_10f8_4bf0 + iVar8 + 1);
            param_1 = 0x14;
            goto LAB_1030_1b13;
          }
        }
      }
      else {
        if (DAT_10f8_3d66 < param_1) {
          param_1 = DAT_10f8_3d66;
        }
        if (0x48 < *(char *)((int)(undefined2 *)&DAT_10f8_4bf0 + iVar8 + 1) + param_1) {
          cVar5 = *(char *)((int)(undefined2 *)&DAT_10f8_4bf0 + iVar8 + 1);
          param_1 = 0x48;
LAB_1030_1b13:
          param_1 = param_1 - cVar5;
        }
      }
      if (param_1 == 0) {
        MESSAGEBEEP(0x2cf0,0,param_2);
        return 1;
      }
      pcVar3 = (char *)((int)(undefined2 *)&DAT_10f8_4bf0 + iVar8 + 1);
      *pcVar3 = *pcVar3 + (char)param_1;
      SETSCROLLPOS(0x2cf0,1,-(*(char *)((int)(undefined2 *)&DAT_10f8_4bf0 + iVar8 + 1) + -100),2);
      SENDDLGITEMMESSAGE(0x2cf0,0,0,(int)*(char *)((int)(undefined2 *)&DAT_10f8_4bf0 + iVar8 + 1),
                         0x400,iVar8 + -0x5d);
      uVar20 = 0xe3;
      uVar19 = 0x400;
      param_1 = DAT_10f8_3d66 - param_1;
      DAT_10f8_3d66 = param_1;
      goto LAB_1030_1b73;
    }
    if (param_3 == 0xde) {
LAB_1030_1948:
      iVar8 = SENDDLGITEMMESSAGE(unaff_CS,0,0,0,0x400,0xe0);
      uVar19 = DAT_10f8_3d28;
      if (iVar8 != 0) {
        GETDLGITEM(0x2cf0,0xe1);
        GETWINDOWTEXT(0x2cf0,0x50,local_a8);
        if (local_a8[0] == 0) {
          return 1;
        }
        pcVar13 = (char *)&DAT_10f8_418e;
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
          local_6 = FUN_1030_0e16(0,local_a8);
          if (local_6 != 0) {
            if ((DAT_10f8_418e != '\0') && (DAT_10f8_4d24 != 0)) {
              DESTROYICON(0x2cf0,DAT_10f8_4d24);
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
            pbVar14 = (byte *)&DAT_10f8_418e;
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
            DAT_10f8_4d24 = local_6;
          }
        }
        if ((DAT_10f8_4eb7 & 2) != 0) {
          uVar20 = 0xdd;
          uVar19 = 0x400;
          param_1 = DAT_10f8_4d24;
          goto LAB_1030_1b73;
        }
        uVar19 = 0xdd;
        iVar8 = DAT_10f8_4d24;
        goto LAB_1030_193c;
      }
    }
    else {
      if (0xde < param_3) {
        if (param_3 != 0xe0) {
          if (param_3 == 0x419) {
            FUN_1000_1dbe(0x105,0,1);
            return 1;
          }
          if (0x47 < param_3 - 0x419) {
            if (param_3 - 0x461 < 3 || param_3 == 0x464) {
              DAT_10f8_4c60 = param_3 - 0x461;
              return 1;
            }
            return 0;
          }
          return 0;
        }
        goto LAB_1030_1948;
      }
      if (param_3 == 1) {
        if (DAT_10f8_3d66 == 0) {
          DAT_10f8_4d6c = _DAT_10f8_4cec;
          DAT_10f8_4d6e = _DAT_10f8_4cee;
        }
        else {
          iVar8 = MESSAGEBOX(unaff_CS,4,0x2cb,0x10f8,0x2dc,0x10f8);
          if (iVar8 != 6) {
            return 1;
          }
        }
        GETDLGITEM();
        GETWINDOWTEXT();
        pbStack_a6 = (byte *)0x0;
        local_a8[0] = 0;
        local_a8[1] = 0;
        DAT_10f8_4d23 = SENDDLGITEMMESSAGE(0x2cf0);
        if (DAT_10f8_4d23 == '\0') {
LAB_1030_1859:
          DAT_10f8_418e = '\0';
        }
        else {
          pbStack_a6 = (byte *)0x17d6;
          GETDLGITEM();
          pbStack_a6 = local_58;
          local_a8[0] = 0x50;
          local_a8[1] = 0;
          GETWINDOWTEXT();
          if (local_58[0] == 0) {
LAB_1030_1854:
            DAT_10f8_4d23 = '\0';
            goto LAB_1030_1859;
          }
          pcVar13 = (char *)&DAT_10f8_418e;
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
            if ((DAT_10f8_418e != '\0') && (DAT_10f8_4d24 != 0)) {
              DESTROYICON(0x2cf0,DAT_10f8_4d24);
            }
            DAT_10f8_4d24 = FUN_1030_0e16(0,local_58);
            if (DAT_10f8_4d24 == 0) goto LAB_1030_1854;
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
            pbVar14 = (byte *)&DAT_10f8_418e;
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
        if (DAT_10f8_4d23 == '\0') {
          DAT_10f8_4d24 = LOADICON(0x2cf0,0x144 - (uint)(DAT_10f8_4d22 == '\0'),0);
        }
        iVar8 = FUN_1008_3168(param_5);
        if (iVar8 == 0) {
          unaff_CS = 0x2cf0;
          MESSAGEBOX(0x1008,0x10,0xb8,0x10f8,0x309,0x10f8);
          uVar19 = 0xffff;
        }
        else {
          FUN_1050_0000();
          FUN_1050_0494(0,0,0);
          unaff_CS = 0x1000;
          FUN_1000_1e96(1);
          uVar19 = 1;
        }
LAB_1030_18a9:
        ENDDIALOG(unaff_CS,uVar19);
        return 1;
      }
      if (param_3 == 2) {
        uVar19 = 0;
        goto LAB_1030_18a9;
      }
      if (param_3 - 2 < 0xb3) {
        return 0;
      }
      if (param_3 != 0xb5 && param_3 != 0xb6) {
        return 0;
      }
      CHECKRADIOBUTTON(unaff_CS,param_3,0xb6,0xb5);
      DAT_10f8_4d22 = param_3 != 0xb5;
      iVar8 = SENDDLGITEMMESSAGE(0x2cf0,0,0,0,0x400,0xe0);
      uVar19 = DAT_10f8_3d28;
      if (iVar8 != 0) {
        return 1;
      }
    }
    DAT_10f8_3d28 = uVar19;
    if ((DAT_10f8_4eb7 & 2) != 0) {
      uVar20 = 0x400;
      param_1 = LOADICON(0x2cf0,0x144 - (uint)(DAT_10f8_4d22 == '\0'),0);
LAB_1030_1b73:
      SENDDLGITEMMESSAGE(0x2cf0,0,0,param_1,uVar19,uVar20);
      return 1;
    }
    iVar8 = LOADICON(0x2cf0,0x144 - (uint)(DAT_10f8_4d22 == '\0'),0);
LAB_1030_193c:
    SETDLGITEMTEXT(0x2cf0,iVar8,0,uVar19);
    return 1;
  }
  if (DAT_10f8_4d6e == 0 && DAT_10f8_4d6c == 0) {
    puVar12 = (undefined1 *)&DAT_10f8_4cec;
    for (iVar8 = 4; iVar8 != 0; iVar8 = iVar8 + -1) {
      puVar2 = puVar12;
      puVar12 = puVar12 + 1;
      *puVar2 = 0x2d;
    }
    local_8 = 0x32;
  }
  else {
    _DAT_10f8_4cec = DAT_10f8_4d6c;
    _DAT_10f8_4cee = DAT_10f8_4d6e;
    local_8 = 0;
  }
  iVar8 = 0;
  do {
    SENDDLGITEMMESSAGE(unaff_CS,0,0,(int)(char)((undefined1 *)&DAT_10f8_4cec)[iVar8],0x400,
                       iVar8 + 0x9e);
    SENDDLGITEMMESSAGE(0x2cf0,100,0,7,0x401,iVar8 + 0x9e);
    iVar6 = GETDLGITEM(0x2cf0,iVar8 + 0xfb);
    if (iVar6 != 0) {
      SETSCROLLRANGE(0x2cf0,0,100,0,2);
      SETSCROLLPOS(0x2cf0,1,0x37,2);
    }
    uVar19 = local_8;
    unaff_CS = 0x2cf0;
    iVar8 = iVar8 + 1;
  } while (iVar8 < 4);
  uVar18 = param_5;
  SENDDLGITEMMESSAGE(0x2cf0,0,0,local_8,0x400,0xe3);
  uVar20 = param_5;
  SENDDLGITEMMESSAGE(0x2cf0,100,0,0,0x401,0xe3);
  DAT_10f8_3d66 = uVar19;
  uVar19 = param_5;
  uVar7 = GETDLGITEM(0x2cf0,0x97);
  SETWINDOWTEXT(0x2cf0,(undefined1 *)&DAT_10f8_40ae,0x10f8,uVar7,uVar19,uVar20,uVar18);
  uVar19 = param_5;
  CHECKRADIOBUTTON(0x2cf0,0xb6 - (uint)(DAT_10f8_4d22 == '\0'),0xb6,0xb5);
  if (DAT_10f8_4d23 == '\0') {
LAB_1030_1677:
    if ((DAT_10f8_4eb7 & 2) == 0) {
      uVar19 = DAT_10f8_3d28;
      iVar8 = LOADICON(0x2cf0,0x144 - (uint)(DAT_10f8_4d22 == '\0'),0);
LAB_1030_16e8:
      SETDLGITEMTEXT(0x2cf0,iVar8,0,uVar19);
      goto LAB_1030_16f1;
    }
    uVar20 = 0x400;
    uVar19 = DAT_10f8_3d28;
    iVar8 = LOADICON(0x2cf0,0x144 - (uint)(DAT_10f8_4d22 == '\0'),0);
  }
  else {
    uVar18 = param_5;
    CHECKDLGBUTTON(0x2cf0,DAT_10f8_4d23,0xe0);
    uVar20 = param_5;
    uVar7 = GETDLGITEM(0x2cf0,0xe1);
    SETWINDOWTEXT(0x2cf0,(undefined1 *)&DAT_10f8_418e,0x10f8,uVar7,uVar20,uVar18,uVar19);
    if ((DAT_10f8_4d24 == 0) &&
       (DAT_10f8_4d24 = FUN_1030_0e16(0,(undefined1 *)&DAT_10f8_418e), DAT_10f8_4d24 == 0)) {
      DAT_10f8_4d23 = '\0';
      uVar19 = param_5;
      CHECKDLGBUTTON(0x2cf0,0,0xe0);
      DAT_10f8_418e = '\0';
      uVar20 = GETDLGITEM(0x2cf0,0xe1);
      SETWINDOWTEXT(0x2cf0,(undefined1 *)&DAT_10f8_418e,0x10f8,uVar20,param_5,uVar19);
      goto LAB_1030_1677;
    }
    if ((DAT_10f8_4eb7 & 2) == 0) {
      uVar19 = 0xdd;
      iVar8 = DAT_10f8_4d24;
      goto LAB_1030_16e8;
    }
    uVar20 = 0xdd;
    uVar19 = 0x400;
    iVar8 = DAT_10f8_4d24;
  }
  SENDDLGITEMMESSAGE(0x2cf0,0,0,iVar8,uVar19,uVar20);
LAB_1030_16f1:
  DAT_10f8_4c60 = 1;
  CHECKRADIOBUTTON(0x2cf0,0x462,0x464,0x461);
  return 1;
}


