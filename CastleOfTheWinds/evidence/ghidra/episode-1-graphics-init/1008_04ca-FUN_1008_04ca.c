// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:04ca; signature and types are provisional.
// Calls: [GDI::CREATECOMPATIBLEDC, USER::GETSYSCOLOR, KERNEL::GETVERSION, GDI::GETSTOCKOBJECT, GDI::DELETEOBJECT, GDI::GETTEXTMETRICS, GDI::CREATESOLIDBRUSH, USER::LOADCURSOR, GDI::CREATECOMPATIBLEBITMAP, USER::RELEASEDC, USER::LOADBITMAP, GDI::SELECTOBJECT, USER::GETSYSTEMMETRICS, USER::GETDC, GDI::CREATEPATTERNBRUSH, GDI::GETDEVICECAPS, GDI::CREATEPEN, FUN_1028_07a8, USER::LOADMENU]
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
    DAT_10f8_4eb7 = DAT_10f8_4eb7 | 2;
  }
  DAT_10f8_3d00 = GETSTOCKOBJECT(0x2cf0,1);
  uVar1 = DAT_10f8_3d28;
  iVar2 = LOADBITMAP(0x2cf0,2,0);
  if (iVar2 == 0) {
    return 0;
  }
  iVar3 = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
  if (iVar3 != 0) {
    DAT_10f8_3d02 = iVar3;
    DELETEOBJECT(0x2cf0,iVar2);
    uVar1 = DAT_10f8_3d28;
    iVar2 = LOADBITMAP(0x2cf0,4,0);
    if (iVar2 == 0) {
      return 0;
    }
    iVar3 = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
    if (iVar3 != 0) {
      DAT_10f8_3d04 = iVar3;
      DELETEOBJECT(0x2cf0,iVar2);
      uVar1 = 0;
      iVar2 = CREATESOLIDBRUSH(0x2cf0,0x8080);
      if (iVar2 == 0) {
        return 0;
      }
      uVar11 = 0;
      DAT_10f8_3d06 = iVar2;
      iVar2 = CREATESOLIDBRUSH(0x2cf0,0x8000);
      if (iVar2 == 0) {
        return 0;
      }
      uVar10 = DAT_10f8_3d28;
      DAT_10f8_3d08 = iVar2;
      iVar2 = LOADBITMAP(0x2cf0,0xb4,0);
      if (iVar2 == 0) {
        return 0;
      }
      iVar3 = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar10,uVar11,uVar1);
      if (iVar3 != 0) {
        DAT_10f8_3d0a = iVar3;
        DELETEOBJECT(0x2cf0,iVar2);
        uVar1 = DAT_10f8_3d28;
        iVar2 = LOADBITMAP(0x2cf0,0xb5,0);
        if (iVar2 == 0) {
          return 0;
        }
        iVar3 = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
        if (iVar3 != 0) {
          DAT_10f8_3d0c = iVar3;
          DELETEOBJECT(0x2cf0,iVar2);
          uVar1 = DAT_10f8_3d28;
          iVar2 = LOADBITMAP(0x2cf0,0xb6,0);
          if (iVar2 == 0) {
            return 0;
          }
          iVar3 = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
          if (iVar3 != 0) {
            DAT_10f8_3d0e = iVar3;
            DELETEOBJECT(0x2cf0,iVar2);
            uVar1 = 0x80;
            iVar2 = CREATESOLIDBRUSH(0x2cf0,0x8080);
            if (iVar2 == 0) {
              return 0;
            }
            DAT_10f8_3d12 = DAT_10f8_3d08;
            DAT_10f8_3d14 = DAT_10f8_3d00;
            DAT_10f8_3d16 = DAT_10f8_3d02;
            DAT_10f8_3d18 = DAT_10f8_3d04;
            DAT_10f8_3d1a = DAT_10f8_3d00;
            DAT_10f8_3d1c = DAT_10f8_3d06;
            DAT_10f8_3d10 = iVar2;
            DAT_10f8_3d1e = GETSTOCKOBJECT(0x2cf0,0,uVar1);
            DAT_10f8_3d22 = DAT_10f8_3d02;
            DAT_10f8_3d24 = DAT_10f8_3d04;
            uVar1 = DAT_10f8_3d28;
            DAT_10f8_3d20 = DAT_10f8_3d1e;
            iVar2 = LOADBITMAP(0x2cf0,0x78,0);
            if (iVar2 == 0) {
              return 0;
            }
            DAT_10f8_41de = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
            if (DAT_10f8_41de != 0) {
              DELETEOBJECT(0x2cf0,iVar2);
              uVar1 = DAT_10f8_3d28;
              iVar2 = LOADBITMAP(0x2cf0,0x79,0);
              if (iVar2 == 0) {
                return 0;
              }
              DAT_10f8_4eaa = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
              if (DAT_10f8_4eaa != 0) {
                DELETEOBJECT(0x2cf0,iVar2);
                uVar1 = DAT_10f8_3d28;
                iVar2 = LOADBITMAP(0x2cf0,0x7a,0);
                if (iVar2 == 0) {
                  return 0;
                }
                DAT_10f8_495c = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
                if (DAT_10f8_495c != 0) {
                  DELETEOBJECT(0x2cf0,iVar2);
                  uVar1 = DAT_10f8_3d28;
                  iVar2 = LOADBITMAP(0x2cf0,0x7b,0);
                  if (iVar2 == 0) {
                    return 0;
                  }
                  DAT_10f8_3cf8 = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
                  if (DAT_10f8_3cf8 != 0) {
                    DELETEOBJECT(0x2cf0,iVar2);
                    uVar1 = DAT_10f8_3d28;
                    iVar2 = LOADBITMAP(0x2cf0,0x7c,0);
                    if (iVar2 == 0) {
                      return 0;
                    }
                    DAT_10f8_4ea2 = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
                    if (DAT_10f8_4ea2 != 0) {
                      DELETEOBJECT(0x2cf0,iVar2);
                      uVar1 = DAT_10f8_3d28;
                      iVar2 = LOADBITMAP(0x2cf0,0x7d,0);
                      if (iVar2 == 0) {
                        return 0;
                      }
                      DAT_10f8_4ea0 = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
                      if (DAT_10f8_4ea0 != 0) {
                        DELETEOBJECT(0x2cf0,iVar2);
                        local_6 = 1;
                        piVar4 = (int *)&DAT_10f8_4e2a;
                        while( true ) {
                          uVar1 = DAT_10f8_3d28;
                          iVar2 = LOADBITMAP(0x2cf0,local_6 + 0xd1,0);
                          if (iVar2 == 0) {
                            return 0;
                          }
                          iVar3 = CREATEPATTERNBRUSH(0x2cf0,iVar2,uVar1);
                          if (iVar3 == 0) break;
                          DELETEOBJECT(0x2cf0,iVar2);
                          piVar5 = piVar4 + 1;
                          *piVar4 = iVar3;
                          local_6 = local_6 + 1;
                          piVar4 = piVar5;
                          if ((int *)&DAT_10f8_4e42 <= piVar5) {
                            DAT_10f8_4e42 = DAT_10f8_3d00;
                            uVar11 = 0;
                            DAT_10f8_4e44 = CREATESOLIDBRUSH(0x2cf0,0x80);
                            uVar1 = DAT_10f8_3d28;
                            DAT_10f8_4c6c = LOADBITMAP(0x2cf0,0x106,0);
                            if (DAT_10f8_4c6c == 0) {
                              return 0;
                            }
                            DAT_10f8_3ce2 = GETSTOCKOBJECT(0x2cf0,0,uVar1,uVar11);
                            if (DAT_10f8_3ce2 == 0) {
                              return 0;
                            }
                            DAT_10f8_3ce8 = GETSTOCKOBJECT(0x2cf0,4);
                            if (DAT_10f8_3ce8 == 0) {
                              return 0;
                            }
                            DAT_10f8_3ce4 = CREATESOLIDBRUSH(0x2cf0,0xff);
                            if (DAT_10f8_3ce4 == 0) {
                              return 0;
                            }
                            DAT_10f8_3ce6 = CREATESOLIDBRUSH(0x2cf0,0);
                            if (DAT_10f8_3ce6 == 0) {
                              return 0;
                            }
                            uVar1 = 0xff;
                            DAT_10f8_3cf0 = CREATESOLIDBRUSH(0x2cf0,0xff00);
                            if (DAT_10f8_3cf0 == 0) {
                              return 0;
                            }
                            uVar11 = 0;
                            DAT_10f8_3cea = CREATESOLIDBRUSH(0x2cf0,0xff00);
                            if (DAT_10f8_3cea == 0) {
                              return 0;
                            }
                            uVar10 = 0;
                            DAT_10f8_3cec = CREATESOLIDBRUSH(0x2cf0,0xffff);
                            if (DAT_10f8_3cec == 0) {
                              return 0;
                            }
                            uVar9 = 0xff;
                            DAT_10f8_3cee = CREATESOLIDBRUSH(0x2cf0,0xff);
                            if (DAT_10f8_3cee == 0) {
                              return 0;
                            }
                            if ((DAT_10f8_4eb7 & 2) == 0) {
                              uVar6 = 0xffffff;
                            }
                            else {
                              uVar6 = GETSYSCOLOR(0x2cf0,0x14,uVar9,uVar10,uVar11,uVar1);
                            }
                            uVar1 = (undefined2)((ulong)uVar6 >> 0x10);
                            DAT_10f8_3cf2 = CREATESOLIDBRUSH(0x2cf0,(int)uVar6);
                            if (DAT_10f8_3cf2 == 0) {
                              return 0;
                            }
                            uVar1 = GETSYSCOLOR(0x2cf0,0x10,uVar1);
                            DAT_10f8_3cf4 = CREATESOLIDBRUSH(0x2cf0,uVar1);
                            if (DAT_10f8_3cf4 == 0) {
                              return 0;
                            }
                            DAT_10f8_4916 = CREATEPEN(0x2cf0,0xff,0,1);
                            if (DAT_10f8_4916 == 0) {
                              return 0;
                            }
                            uVar9 = 0;
                            DAT_10f8_3d72 = LOADCURSOR(0x2cf0,0x7f00,0);
                            uVar10 = 0;
                            DAT_10f8_3d74 = LOADCURSOR(0x2cf0,0x7f03,0);
                            uVar11 = 0;
                            DAT_10f8_3d76 = LOADCURSOR(0x2cf0,0x7f02,0);
                            uVar1 = 0;
                            DAT_10f8_3d78 = LOADCURSOR(0x2cf0,0x7f80,0);
                            DAT_10f8_4c66 = GETSTOCKOBJECT(0x2cf0,7,uVar1,uVar11,uVar10,uVar9);
                            DAT_10f8_4c68 = GETSTOCKOBJECT(0x2cf0,6);
                            DAT_10f8_4c6a = GETSTOCKOBJECT(0x2cf0,8);
                            iVar2 = 1;
                            piVar4 = (int *)&DAT_10f8_4c72;
                            do {
                              uVar1 = DAT_10f8_3d28;
                              iVar3 = LOADBITMAP(0x2cf0,iVar2 + 0x12,0);
                              *piVar4 = iVar3;
                              if (iVar3 == 0) {
                                return 0;
                              }
                              iVar2 = iVar2 + 1;
                              piVar4 = piVar4 + 1;
                            } while (piVar4 < (int *)&DAT_10f8_4cba);
                            DAT_10f8_4124 = GETSYSTEMMETRICS(0x2cf0,0,uVar1);
                            DAT_10f8_4126 = GETSYSTEMMETRICS(0x2cf0,1);
                            iVar2 = GETDC(0x2cf0,0);
                            if (iVar2 == 0) {
                              return 0;
                            }
                            iVar3 = iVar2;
                            GETTEXTMETRICS(0x2cf0,(undefined2 *)&DAT_10f8_4cc2,0x10f8);
                            DAT_10f8_4132 = DAT_10f8_4ccc;
                            DAT_10f8_4134 = DAT_10f8_4cca + DAT_10f8_4cc2;
                            DAT_10f8_413c = CREATECOMPATIBLEDC(0x2cf0,iVar2,iVar3);
                            if ((((DAT_10f8_413c == 0) ||
                                 (DAT_10f8_413e = CREATECOMPATIBLEDC(0x2cf0,iVar2),
                                 DAT_10f8_413e == 0)) ||
                                (DAT_10f8_4144 = CREATECOMPATIBLEBITMAP(0x2cf0,0x20,0x20),
                                DAT_10f8_4144 == 0)) ||
                               (((DAT_10f8_4146 = CREATECOMPATIBLEBITMAP(0x2cf0,0x20,0x20),
                                 DAT_10f8_4146 == 0 ||
                                 (DAT_10f8_4148 = SELECTOBJECT(0x2cf0,DAT_10f8_4144),
                                 DAT_10f8_4148 == 0)) ||
                                (iVar3 = SELECTOBJECT(0x2cf0,DAT_10f8_4146), iVar3 == 0)))) {
                              RELEASEDC(0x2cf0,iVar2);
                              return 0;
                            }
                            iVar8 = iVar2;
                            DAT_10f8_4130 = GETDEVICECAPS(0x2cf0,0x18);
                            iVar7 = iVar2;
                            DAT_10f8_414a = GETDEVICECAPS(0x2cf0,0x58);
                            iVar3 = iVar2;
                            DAT_10f8_414c = GETDEVICECAPS(0x2cf0,0x5a);
                            uVar1 = 0;
                            RELEASEDC(0x2cf0,iVar2);
                            FUN_1028_07a8(uVar1,iVar3,iVar7,iVar8);
                            if (DAT_10f8_3d82 == 0) {
                              return 0;
                            }
                            DAT_10f8_3d26 = LOADMENU(0x1028,0xb8,0x10f8);
                            if (DAT_10f8_3d26 == 0) {
                              return 0;
                            }
                            DAT_10f8_4eb0 = LOADMENU(0x2cf0,0xe2,0x10f8);
                            if (DAT_10f8_4eb0 == 0) {
                              return 0;
                            }
                            DAT_10f8_4d8a = LOADMENU(0x2cf0,0xdc,0x10f8);
                            if (DAT_10f8_4d8a == 0) {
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
  DELETEOBJECT(0x2cf0);
  return 0;
}


