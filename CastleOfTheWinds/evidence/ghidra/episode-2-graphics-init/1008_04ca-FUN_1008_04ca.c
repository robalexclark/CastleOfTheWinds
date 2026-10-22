// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:04ca; signature and types are provisional.
// Calls: [GDI::CREATECOMPATIBLEDC, USER::GETSYSCOLOR, KERNEL::GETVERSION, GDI::GETSTOCKOBJECT, GDI::DELETEOBJECT, GDI::GETTEXTMETRICS, GDI::CREATESOLIDBRUSH, USER::LOADCURSOR, GDI::CREATECOMPATIBLEBITMAP, USER::RELEASEDC, USER::LOADBITMAP, GDI::SELECTOBJECT, USER::GETSYSTEMMETRICS, USER::GETDC, GDI::CREATEPATTERNBRUSH, GDI::GETDEVICECAPS, GDI::CREATEPEN, FUN_10d0_0782, USER::LOADMENU]
// Callers: [FUN_1000_0000]

undefined2 __cdecl16far FUN_1008_04ca(void)

{
  undefined2 uVar1;
  int iVar2;
  int iVar3;
  int *piVar4;
  int *piVar5;
  undefined4 uVar6;
  int iVar7;
  int iVar8;
  undefined2 uVar9;
  undefined2 uVar10;
  undefined2 uVar11;
  int local_6;
  
  uVar1 = GETVERSION();
  if (((char)uVar1 == '\x03') && ((char)((uint)uVar1 >> 8) != '\0')) {
    DAT_10d8_4fcf = DAT_10d8_4fcf | 2;
  }
  DAT_10d8_3d10 = GETSTOCKOBJECT(0x32f0,1);
  uVar1 = DAT_10d8_3d38;
  iVar2 = LOADBITMAP(0x32f0,2,0);
  if (iVar2 == 0) {
    return 0;
  }
  iVar3 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
  if (iVar3 != 0) {
    DAT_10d8_3d12 = iVar3;
    DELETEOBJECT(0x32f0,iVar2);
    uVar1 = DAT_10d8_3d38;
    iVar2 = LOADBITMAP(0x32f0,4,0);
    if (iVar2 == 0) {
      return 0;
    }
    iVar3 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
    if (iVar3 != 0) {
      DAT_10d8_3d14 = iVar3;
      DELETEOBJECT(0x32f0,iVar2);
      uVar1 = 0;
      iVar2 = CREATESOLIDBRUSH(0x32f0,0x8080);
      if (iVar2 == 0) {
        return 0;
      }
      uVar11 = 0;
      DAT_10d8_3d16 = iVar2;
      iVar2 = CREATESOLIDBRUSH(0x32f0,0x8000);
      if (iVar2 == 0) {
        return 0;
      }
      uVar10 = DAT_10d8_3d38;
      DAT_10d8_3d18 = iVar2;
      iVar2 = LOADBITMAP(0x32f0,0xb4,0);
      if (iVar2 == 0) {
        return 0;
      }
      iVar3 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar10,uVar11,uVar1);
      if (iVar3 != 0) {
        DAT_10d8_3d1a = iVar3;
        DELETEOBJECT(0x32f0,iVar2);
        uVar1 = DAT_10d8_3d38;
        iVar2 = LOADBITMAP(0x32f0,0xb5,0);
        if (iVar2 == 0) {
          return 0;
        }
        iVar3 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
        if (iVar3 != 0) {
          DAT_10d8_3d1c = iVar3;
          DELETEOBJECT(0x32f0,iVar2);
          uVar1 = DAT_10d8_3d38;
          iVar2 = LOADBITMAP(0x32f0,0xb6,0);
          if (iVar2 == 0) {
            return 0;
          }
          iVar3 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
          if (iVar3 != 0) {
            DAT_10d8_3d1e = iVar3;
            DELETEOBJECT(0x32f0,iVar2);
            uVar1 = 0x80;
            iVar2 = CREATESOLIDBRUSH(0x32f0,0x8080);
            if (iVar2 == 0) {
              return 0;
            }
            DAT_10d8_3d22 = DAT_10d8_3d18;
            DAT_10d8_3d24 = DAT_10d8_3d10;
            DAT_10d8_3d26 = DAT_10d8_3d12;
            DAT_10d8_3d28 = DAT_10d8_3d14;
            DAT_10d8_3d2a = DAT_10d8_3d10;
            DAT_10d8_3d2c = DAT_10d8_3d16;
            DAT_10d8_3d20 = iVar2;
            DAT_10d8_3d2e = GETSTOCKOBJECT(0x32f0,0,uVar1);
            DAT_10d8_3d32 = DAT_10d8_3d12;
            DAT_10d8_3d34 = DAT_10d8_3d14;
            uVar1 = DAT_10d8_3d38;
            DAT_10d8_3d30 = DAT_10d8_3d2e;
            iVar2 = LOADBITMAP(0x32f0,0x78,0);
            if (iVar2 == 0) {
              return 0;
            }
            DAT_10d8_42e4 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
            if (DAT_10d8_42e4 != 0) {
              DELETEOBJECT(0x32f0,iVar2);
              uVar1 = DAT_10d8_3d38;
              iVar2 = LOADBITMAP(0x32f0,0x79,0);
              if (iVar2 == 0) {
                return 0;
              }
              DAT_10d8_4fc2 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
              if (DAT_10d8_4fc2 != 0) {
                DELETEOBJECT(0x32f0,iVar2);
                uVar1 = DAT_10d8_3d38;
                iVar2 = LOADBITMAP(0x32f0,0x7a,0);
                if (iVar2 == 0) {
                  return 0;
                }
                DAT_10d8_4a62 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
                if (DAT_10d8_4a62 != 0) {
                  DELETEOBJECT(0x32f0,iVar2);
                  uVar1 = DAT_10d8_3d38;
                  iVar2 = LOADBITMAP(0x32f0,0x7b,0);
                  if (iVar2 == 0) {
                    return 0;
                  }
                  DAT_10d8_3d08 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
                  if (DAT_10d8_3d08 != 0) {
                    DELETEOBJECT(0x32f0,iVar2);
                    uVar1 = DAT_10d8_3d38;
                    iVar2 = LOADBITMAP(0x32f0,0x7c,0);
                    if (iVar2 == 0) {
                      return 0;
                    }
                    DAT_10d8_4fba = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
                    if (DAT_10d8_4fba != 0) {
                      DELETEOBJECT(0x32f0,iVar2);
                      uVar1 = DAT_10d8_3d38;
                      iVar2 = LOADBITMAP(0x32f0,0x7d,0);
                      if (iVar2 == 0) {
                        return 0;
                      }
                      DAT_10d8_4fb8 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
                      if (DAT_10d8_4fb8 != 0) {
                        DELETEOBJECT(0x32f0,iVar2);
                        local_6 = 1;
                        piVar4 = (int *)&DAT_10d8_4f2a;
                        while( true ) {
                          uVar1 = DAT_10d8_3d38;
                          iVar2 = LOADBITMAP(0x32f0,local_6 + 0xd1,0);
                          if (iVar2 == 0) {
                            return 0;
                          }
                          iVar3 = CREATEPATTERNBRUSH(0x32f0,iVar2,uVar1);
                          if (iVar3 == 0) break;
                          DELETEOBJECT(0x32f0,iVar2);
                          piVar5 = piVar4 + 1;
                          *piVar4 = iVar3;
                          local_6 = local_6 + 1;
                          piVar4 = piVar5;
                          if ((int *)&DAT_10d8_4f42 <= piVar5) {
                            DAT_10d8_4f42 = DAT_10d8_3d10;
                            uVar11 = 0;
                            DAT_10d8_4f44 = CREATESOLIDBRUSH(0x32f0,0x80);
                            uVar1 = DAT_10d8_3d38;
                            DAT_10d8_4d72 = LOADBITMAP(0x32f0,0x106,0);
                            if (DAT_10d8_4d72 == 0) {
                              return 0;
                            }
                            DAT_10d8_3cf2 = GETSTOCKOBJECT(0x32f0,0,uVar1,uVar11);
                            if (DAT_10d8_3cf2 == 0) {
                              return 0;
                            }
                            DAT_10d8_3cf8 = GETSTOCKOBJECT(0x32f0,4);
                            if (DAT_10d8_3cf8 == 0) {
                              return 0;
                            }
                            DAT_10d8_3cf4 = CREATESOLIDBRUSH(0x32f0,0xff);
                            if (DAT_10d8_3cf4 == 0) {
                              return 0;
                            }
                            DAT_10d8_3cf6 = CREATESOLIDBRUSH(0x32f0,0);
                            if (DAT_10d8_3cf6 == 0) {
                              return 0;
                            }
                            uVar1 = 0xff;
                            DAT_10d8_3d00 = CREATESOLIDBRUSH(0x32f0,0xff00);
                            if (DAT_10d8_3d00 == 0) {
                              return 0;
                            }
                            uVar11 = 0;
                            DAT_10d8_3cfa = CREATESOLIDBRUSH(0x32f0,0xff00);
                            if (DAT_10d8_3cfa == 0) {
                              return 0;
                            }
                            uVar10 = 0;
                            DAT_10d8_3cfc = CREATESOLIDBRUSH(0x32f0,0xffff);
                            if (DAT_10d8_3cfc == 0) {
                              return 0;
                            }
                            uVar9 = 0xff;
                            DAT_10d8_3cfe = CREATESOLIDBRUSH(0x32f0,0xff);
                            if (DAT_10d8_3cfe == 0) {
                              return 0;
                            }
                            if ((DAT_10d8_4fcf & 2) == 0) {
                              uVar6 = 0xffffff;
                            }
                            else {
                              uVar6 = GETSYSCOLOR(0x32f0,0x14,uVar9,uVar10,uVar11,uVar1);
                            }
                            uVar1 = (undefined2)((ulong)uVar6 >> 0x10);
                            DAT_10d8_3d02 = CREATESOLIDBRUSH(0x32f0,(int)uVar6);
                            if (DAT_10d8_3d02 == 0) {
                              return 0;
                            }
                            uVar1 = GETSYSCOLOR(0x32f0,0x10,uVar1);
                            DAT_10d8_3d04 = CREATESOLIDBRUSH(0x32f0,uVar1);
                            if (DAT_10d8_3d04 == 0) {
                              return 0;
                            }
                            DAT_10d8_4a1c = CREATEPEN(0x32f0,0xff,0,1);
                            if (DAT_10d8_4a1c == 0) {
                              return 0;
                            }
                            uVar9 = 0;
                            DAT_10d8_3d82 = LOADCURSOR(0x32f0,0x7f00,0);
                            uVar10 = 0;
                            DAT_10d8_3d84 = LOADCURSOR(0x32f0,0x7f03,0);
                            uVar11 = 0;
                            DAT_10d8_3d86 = LOADCURSOR(0x32f0,0x7f02,0);
                            uVar1 = 0;
                            DAT_10d8_3d88 = LOADCURSOR(0x32f0,0x7f80,0);
                            DAT_10d8_4d6c = GETSTOCKOBJECT(0x32f0,7,uVar1,uVar11,uVar10,uVar9);
                            DAT_10d8_4d6e = GETSTOCKOBJECT(0x32f0,6);
                            DAT_10d8_4d70 = GETSTOCKOBJECT(0x32f0,8);
                            iVar2 = 1;
                            piVar4 = (int *)&DAT_10d8_4d78;
                            do {
                              uVar1 = DAT_10d8_3d38;
                              iVar3 = LOADBITMAP(0x32f0,iVar2 + 0x12,0);
                              *piVar4 = iVar3;
                              if (iVar3 == 0) {
                                return 0;
                              }
                              iVar2 = iVar2 + 1;
                              piVar4 = piVar4 + 1;
                            } while (piVar4 < (int *)&DAT_10d8_4dc0);
                            DAT_10d8_422a = GETSYSTEMMETRICS(0x32f0,0,uVar1);
                            DAT_10d8_422c = GETSYSTEMMETRICS(0x32f0,1);
                            iVar2 = GETDC(0x32f0,0);
                            if (iVar2 == 0) {
                              return 0;
                            }
                            iVar3 = iVar2;
                            GETTEXTMETRICS(0x32f0,(undefined2 *)&DAT_10d8_4dc8,0x10d8);
                            DAT_10d8_4238 = DAT_10d8_4dd2;
                            DAT_10d8_423a = DAT_10d8_4dd0 + DAT_10d8_4dc8;
                            DAT_10d8_4242 = CREATECOMPATIBLEDC(0x32f0,iVar2,iVar3);
                            if ((((DAT_10d8_4242 == 0) ||
                                 (DAT_10d8_4244 = CREATECOMPATIBLEDC(0x32f0,iVar2),
                                 DAT_10d8_4244 == 0)) ||
                                (DAT_10d8_424a = CREATECOMPATIBLEBITMAP(0x32f0,0x20,0x20),
                                DAT_10d8_424a == 0)) ||
                               (((DAT_10d8_424c = CREATECOMPATIBLEBITMAP(0x32f0,0x20,0x20),
                                 DAT_10d8_424c == 0 ||
                                 (DAT_10d8_424e = SELECTOBJECT(0x32f0,DAT_10d8_424a),
                                 DAT_10d8_424e == 0)) ||
                                (iVar3 = SELECTOBJECT(0x32f0,DAT_10d8_424c), iVar3 == 0)))) {
                              RELEASEDC(0x32f0,iVar2);
                              return 0;
                            }
                            iVar8 = iVar2;
                            DAT_10d8_4236 = GETDEVICECAPS(0x32f0,0x18);
                            iVar7 = iVar2;
                            DAT_10d8_4250 = GETDEVICECAPS(0x32f0,0x58);
                            iVar3 = iVar2;
                            DAT_10d8_4252 = GETDEVICECAPS(0x32f0,0x5a);
                            uVar1 = 0;
                            RELEASEDC(0x32f0,iVar2);
                            FUN_10d0_0782(uVar1,iVar3,iVar7,iVar8);
                            if (DAT_10d8_3d94 == 0) {
                              return 0;
                            }
                            DAT_10d8_3d36 = LOADMENU(0x10d0,0xb8,0x10d8);
                            if (DAT_10d8_3d36 == 0) {
                              return 0;
                            }
                            DAT_10d8_4fc8 = LOADMENU(0x32f0,0xe2,0x10d8);
                            if (DAT_10d8_4fc8 == 0) {
                              return 0;
                            }
                            DAT_10d8_4e90 = LOADMENU(0x32f0,0xdc,0x10d8);
                            if (DAT_10d8_4e90 == 0) {
                              return 0;
                            }
                            return 1;
                          }
                        }
                      }
                    }
                  }
                }
              }
            }
          }
        }
      }
    }
  }
  DELETEOBJECT(0x32f0);
  return 0;
}


