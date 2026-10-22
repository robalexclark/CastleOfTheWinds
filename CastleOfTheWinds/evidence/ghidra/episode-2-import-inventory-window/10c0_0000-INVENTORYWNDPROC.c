// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c0:0000; signature and types are provisional.
// Calls: [USER::MOVEWINDOW, USER::SHOWCURSOR, USER::SETCURSOR, FUN_10c8_0d28, USER::LOADCURSOR, FUN_1050_1212, GDI::PLAYMETAFILE, USER::SETCURSORPOS, FUN_10c8_087c, FUN_10d0_0eda, FUN_10c8_0958, USER::UPDATEWINDOW, FUN_1020_0000, FUN_10c8_0cae, USER::DEFWINDOWPROC, USER::BRINGWINDOWTOTOP, FUN_10c8_0c30, USER::CREATEWINDOW, FUN_10d0_0000, USER::GETCURSORPOS, GDI::SETMAPMODE, USER::POSTMESSAGE, GDI::SETWINDOWEXT, USER::BEGINPAINT, FUN_10d0_0830, FUN_1048_0000, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, USER::SCREENTOCLIENT, FUN_1020_04a4, FUN_10d0_0782, GDI::SELECTOBJECT, FUN_10c8_0ed2, USER::GETWINDOWWORD, USER::SETFOCUS, GDI::SETWINDOWORG, USER::INTERSECTRECT, FUN_1060_0808, FUN_1050_0caa, USER::ENDPAINT, USER::SETRECT, USER::CLIENTTOSCREEN, GDI::SETVIEWPORTEXT, USER::DRAWTEXT, FUN_10c8_08f0, FUN_10c8_194a, USER::GETCLIENTRECT, USER::SETCAPTURE, FUN_10c8_1a2a, USER::GETKEYSTATE, FUN_10d0_0298, GDI::RECTANGLE, GDI::SETVIEWPORTORG, USER::ISICONIC, FUN_10c8_1994, FUN_10c8_0c78, FUN_1040_1d70, FUN_10c8_0df2, USER::DRAWICON]
// Callers: []

void __stdcall16far
INVENTORYWNDPROC(int *param_1,undefined2 *param_2,uint param_3,uint param_4,int *param_5)

{
  undefined2 *puVar1;
  byte bVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  int iVar6;
  undefined2 *puVar7;
  int *piVar8;
  int unaff_BP;
  int *piVar9;
  int *piVar10;
  int iVar11;
  undefined2 *puVar12;
  int *unaff_CS;
  undefined2 uVar13;
  int *unaff_SS;
  undefined2 uVar14;
  int in_stack_0000fe36;
  undefined1 local_1bc [80];
  undefined1 local_16c [80];
  undefined1 local_11c [80];
  undefined1 local_cc [80];
  undefined1 local_7c [4];
  undefined1 local_78 [28];
  undefined1 local_5c [4];
  uint local_58;
  undefined1 local_54 [4];
  uint local_50;
  uint local_4e;
  undefined1 local_4c [4];
  uint local_48;
  uint local_46;
  undefined2 local_44;
  undefined2 local_42;
  undefined2 local_3c;
  int local_3a;
  undefined2 uStack_38;
  int local_36;
  int *local_34;
  undefined2 *local_32;
  int *local_30;
  undefined2 *local_2e;
  int *local_2c;
  undefined2 *local_2a;
  int *local_28;
  undefined2 *local_26;
  undefined2 local_24;
  undefined2 local_22;
  undefined2 local_20;
  undefined2 local_1e;
  int local_1c;
  int local_1a;
  int local_18;
  int local_16;
  int local_14;
  undefined4 local_12;
  int *local_e;
  undefined2 *local_c;
  int *local_a;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  piVar8 = (int *)DAT_10d8_425c;
                    /* Segment:    25
                       Offset:     000407f0
                       Length:     102c
                       Min Alloc:  102c
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_4 == 0xf) {
    iVar11 = 0;
    local_e = (int *)BEGINPAINT(unaff_CS,local_7c,unaff_SS,param_5);
    if (local_e == (int *)0x0) {
      return;
    }
    if (DAT_10d8_3d94 != 0) {
      param_5 = local_e;
      iVar11 = SELECTOBJECT(0x32f0,DAT_10d8_3d94);
    }
    local_8._2_2_ = (int *)&DAT_10d8_078e;
    local_c = (undefined2 *)0x0;
    iVar3 = LOCALLOCK(0x32f0,DAT_10d8_4ef0,param_5);
    local_a = (int *)(iVar3 + 0x28);
    local_12._2_2_ = iVar11;
    do {
      iVar11 = INTERSECTRECT(0x32f0,local_8._2_2_ + 1,0x10d8,local_78,unaff_SS,&local_3c);
      if (iVar11 != 0) {
        iVar11 = 0;
        if ((DAT_10d8_4a1a == -1) && (local_c == (undefined2 *)DAT_10d8_425c)) {
          iVar11 = SELECTOBJECT(0x32f0,DAT_10d8_4a1c);
        }
        RECTANGLE(0x32f0,local_8._2_2_[4],local_8._2_2_[3],local_8._2_2_[2],local_8._2_2_[1]);
        if (iVar11 != 0) {
          SELECTOBJECT(0x32f0,iVar11);
        }
        local_3c = local_8._2_2_[1];
        local_3a = local_8._2_2_[2];
        uStack_38 = local_8._2_2_[3];
        local_36 = local_8._2_2_[4];
        piVar8 = (int *)((int)local_a + 3);
        if (*piVar8 == 0) {
          uVar13 = 0x1048;
          FUN_1048_0000(local_16c,*local_8._2_2_);
          local_3a = local_3a + 0x20;
        }
        else {
          iVar11 = FUN_1050_0caa(*(undefined2 *)*piVar8);
          if (iVar11 != 0) {
            DRAWICON(0x1050,iVar11,local_8._2_2_[2] + 2,
                     (DAT_10d8_078a - 0x20U >> 1) + local_8._2_2_[1]);
          }
          local_36 = 0;
          local_3a = 0;
          FUN_1060_0808(1,0,local_16c,*piVar8);
          uVar13 = 0x32f0;
          local_8._0_2_ = (int *)DRAWTEXT(0x1060,0x410,&local_3c,unaff_SS,0xffff,local_16c,unaff_SS)
          ;
          local_3c = local_8._2_2_[1];
          uStack_38 = local_8._2_2_[3];
          local_3a = local_8._2_2_[2] + 0x22;
          local_36 = local_8._2_2_[4] + -1;
          if ((int *)(local_36 - local_3a) < (int *)local_8) {
            local_3a = local_36 - (int)(int *)local_8;
          }
        }
        DRAWTEXT(uVar13,0x11,&local_3c,unaff_SS,0xffff,local_16c,unaff_SS);
      }
      local_8._2_2_ = local_8._2_2_ + 5;
      local_a = (int *)((int)local_a + 5);
      local_c = (undefined2 *)((int)local_c + 1);
    } while ((int)local_c < 0xf);
    if (local_12._2_2_ != 0) {
      SELECTOBJECT(0x32f0,local_12._2_2_);
    }
    LOCALUNLOCK(0x32f0,DAT_10d8_4ef0);
    if (DAT_10d8_4dc4 != 0) {
      SETRECT(0x32f0,DAT_10d8_078c * 6,DAT_10d8_078a << 2,DAT_10d8_078c,DAT_10d8_078a,&local_44);
      iVar11 = INTERSECTRECT(0x32f0,&local_44,unaff_SS,local_78,unaff_SS,&local_3c);
      if (iVar11 != 0) {
        SETMAPMODE(0x32f0,8);
        SETVIEWPORTORG(0x32f0,local_42,local_44);
        SETVIEWPORTEXT(0x32f0,DAT_10d8_078c << 2,DAT_10d8_078a * 3);
        SETWINDOWORG(0x32f0,0,0);
        SETWINDOWEXT(0x32f0,0x1eae,0x1380);
        PLAYMETAFILE(0x32f0,DAT_10d8_4dc4);
        SETMAPMODE(0x32f0,1);
      }
    }
    ENDPAINT(0x32f0,local_7c,unaff_SS);
    return;
  }
  if (0xf < param_4) {
    if (param_4 == 0x201) {
      local_2c = param_1;
      local_2a = param_2;
      iVar11 = FUN_10c8_0c30(param_1,param_2);
      if (iVar11 == -1) {
        return;
      }
      if (DAT_10d8_425c != iVar11) {
        FUN_10c8_0c78(DAT_10d8_425c);
        DAT_10d8_425c = iVar11;
        FUN_10c8_0c78(iVar11);
      }
      FUN_10c8_087c(0xffff);
      DAT_10d8_4e92 = (undefined2 *)*(undefined2 *)(*DAT_10d8_4ef0 + iVar11 * 5 + 0x2b);
      if (DAT_10d8_4e92 == (undefined2 *)0x0) {
        return;
      }
      SETCAPTURE(0x10c8,param_5);
      DAT_10d8_4fd4 = FUN_1050_1212(((undefined1 *)*DAT_10d8_4e92)[1],*(undefined1 *)*DAT_10d8_4e92)
      ;
      SETCURSOR(0x1050,DAT_10d8_4fd4);
      DAT_10d8_0098 = 4;
      DAT_10d8_0782 = iVar11;
      return;
    }
    if (param_4 < 0x202) {
      if (param_4 == 0x100) {
        if ((param_3 == 9) && (DAT_10d8_4e92 == (undefined2 *)0x0)) {
LAB_10c0_0500:
          FUN_10c8_087c(in_stack_0000fe36);
          return;
        }
        if (DAT_10d8_4e92 == (undefined2 *)0x0) {
          if (DAT_10d8_4a1a == -1) {
            local_a = (int *)DAT_10d8_425c;
            if (param_3 == 0xd) {
              unaff_CS = (int *)0x32f0;
              iVar11 = ISICONIC();
              if (iVar11 != 0) goto switchD_10c0_0029_caseD_3;
              uVar5 = GETKEYSTATE(0x32f0,0x10);
              if ((uVar5 & 0x8000) == 0) {
                DAT_10d8_4e92 =
                     (undefined2 *)*(undefined2 *)(*DAT_10d8_4ef0 + DAT_10d8_425c * 5 + 0x2b);
                local_8 = (int *)CONCAT22(local_8._2_2_,(int *)local_8);
                if (DAT_10d8_4e92 != (undefined2 *)0x0) {
                  uVar13 = 0x10c8;
                  iVar11 = FUN_10c8_0cae(DAT_10d8_4e92);
                  if (iVar11 == -1) {
                    if (DAT_10d8_423c == 0) {
                      uVar13 = 0x32f0;
                      SHOWCURSOR(0x10c8,1);
                    }
                    SETCAPTURE(uVar13,param_5);
                    DAT_10d8_4fd4 =
                         FUN_1050_1212(((undefined1 *)*DAT_10d8_4e92)[1],
                                       *(undefined1 *)*DAT_10d8_4e92);
                    SETCURSOR(0x1050,DAT_10d8_4fd4);
                    DAT_10d8_0098 = 4;
                    DAT_10d8_0782 = DAT_10d8_425c;
                    local_8 = (int *)CONCAT22(local_8._2_2_,(int *)local_8);
                  }
                  else {
                    DAT_10d8_4e92 = (undefined2 *)0x0;
                    DAT_10d8_0782 = -1;
                    local_8 = (int *)CONCAT22(local_8._2_2_,(int *)local_8);
                  }
                }
              }
              else {
                local_12._0_2_ = (int *)0x0;
                if ((DAT_10d8_4e92 == (undefined2 *)0x0) &&
                   (local_e = (int *)*(int *)(*DAT_10d8_4ef0 + DAT_10d8_425c * 5 + 0x2b),
                   local_8 = (int *)CONCAT22(local_8._2_2_,(int *)local_8), local_e != (int *)0x0))
                {
                  piVar8 = DAT_10d8_4e8e;
                  GETCLIENTRECT(0x32f0,local_4c,unaff_SS);
                  if (DAT_10d8_04d2 != -1) {
                    local_12._0_2_ = (int *)0x2;
                  }
                  local_8 = (int *)FUN_10d0_0eda((int *)local_12,local_e);
                  iVar3 = (int)(int *)local_8 + DAT_10d8_4238;
                  iVar11 = (int)((ulong)local_8 >> 0x10) + DAT_10d8_423a;
                  local_c = (undefined2 *)*(int *)(DAT_10d8_425c * 10 + 0x790);
                  local_12._2_2_ = *(int *)(DAT_10d8_425c * 10 + 0x792);
                  if (local_48 < (uint)((int)local_c + iVar3)) {
                    local_c = (undefined2 *)(local_48 - iVar3);
                  }
                  iVar6 = local_12._2_2_;
                  if (local_46 < (uint)(local_12._2_2_ + iVar11)) {
                    iVar6 = local_46 - iVar11;
                  }
                  DAT_10d8_4fd0 =
                       CREATEWINDOW(0x10d0,0,0,DAT_10d8_3d38,0,param_5,iVar11,iVar3,iVar6,local_c,0,
                                    0x5680,0,0,0xfc,0x10d8,piVar8);
                  if (DAT_10d8_4fd0 != 0) {
                    BRINGWINDOWTOTOP(0x32f0,DAT_10d8_4fd0);
                    SETFOCUS(0x32f0,DAT_10d8_4fd0);
                  }
                }
              }
            }
            else if (param_3 == 0x1b) {
              FUN_1020_04a4(0x34);
              local_8 = (int *)CONCAT22(local_8._2_2_,(int *)local_8);
            }
            else {
              if ((param_3 - 0x1b < 6) || (7 < param_3 - 0x21)) goto switchD_10c0_0029_caseD_3;
              DAT_10d8_425c = (int)*(char *)(DAT_10d8_425c * 8 + param_3 + 0xe65);
              local_8 = (int *)CONCAT22(local_8._2_2_,(int *)local_8);
            }
            piVar8 = local_a;
            if (local_a == (int *)DAT_10d8_425c) {
              return;
            }
            goto LAB_10c0_0785;
          }
LAB_10c0_07f0:
          iVar3 = DAT_10d8_4a1a * 0x11;
          puVar12 = (undefined2 *)((int)(undefined2 *)&DAT_10d8_4c66 + iVar3);
          local_8._0_2_ = (int *)*puVar12;
          local_8._2_2_ = (int *)(uint)*(byte *)(iVar3 + 0x4c70);
          iVar11 = *(int *)(iVar3 + 0x4c73);
          local_14 = iVar11;
          if (((iVar11 != -1) || (param_3 == 0x73)) || (param_3 == 0x1b)) {
            if (*(int *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar3) == 0) {
              piVar8 = local_a;
              if ((param_3 != 0x1b) && (param_3 != 0x73)) goto switchD_10c0_0029_caseD_3;
            }
            else {
              piVar8 = (int *)*(int *)(*(int *)*(undefined2 *)
                                                ((int)(undefined2 *)&DAT_10d8_4c75 + iVar3) + 0x24);
            }
            iVar6 = iVar11;
            if (param_3 == 0x73) {
              uVar5 = GETKEYSTATE(unaff_CS,0x11);
              unaff_CS = (int *)0x32f0;
              if ((uVar5 & 0x8000) != 0) {
                unaff_CS = (int *)0x32f0;
                POSTMESSAGE(0x32f0,0,0,0,0x10);
                local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
LAB_10c0_0b16:
                if (local_14 == iVar6) {
                  return;
                }
                local_c = (undefined2 *)GETWINDOWWORD(unaff_CS,6);
                local_a = (int *)GETWINDOWWORD(0x32f0,2);
                *(int *)(iVar3 + 0x4c73) = iVar6;
                FUN_10c8_08f0(local_a,local_8._2_2_,local_14,(int *)local_8);
                uVar13 = 0x10c8;
                FUN_10c8_08f0(local_a,local_8._2_2_,iVar6,(int *)local_8);
                if ((int)local_8._2_2_ * (int)local_a - iVar6 == 0 ||
                    (int)local_8._2_2_ * (int)local_a < iVar6) {
                  iVar11 = ((int)local_a + (int)local_c) * (int)local_8._2_2_;
                  param_5 = (int *)local_8;
                  if (iVar11 - iVar6 != 0 && iVar6 <= iVar11) goto LAB_10c0_0796;
                  iVar6 = (iVar6 / (int)local_8._2_2_ - (int)local_c) + 1;
                }
                else {
                  iVar6 = iVar6 / (int)local_8._2_2_;
                }
                uVar13 = 0x32f0;
                POSTMESSAGE(0x10c8,iVar6,0,4,0x115);
                param_5 = (int *)local_8;
LAB_10c0_0796:
                UPDATEWINDOW(uVar13,param_5);
                return;
              }
            }
            else if (param_3 < 0x74) {
              bVar2 = (byte)param_3;
              if (bVar2 == 0x23) {
                local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                if ((int)local_8._2_2_ + iVar11 + -1 < (int)piVar8) {
                  iVar11 = (int)local_8._2_2_ + iVar11 + -1;
                  goto LAB_10c0_0aa2;
                }
              }
              else if (bVar2 < 0x24) {
                if (bVar2 == 0xd) {
                  iVar4 = ISICONIC(unaff_CS,(int *)local_8);
                  unaff_CS = (int *)0x32f0;
                  if ((iVar4 != 0) || (*(int *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar3) == 0))
                  goto switchD_10c0_0029_caseD_3;
                  unaff_CS = (int *)0x32f0;
                  uVar5 = GETKEYSTATE(0x32f0,0x10);
                  if ((uVar5 & 0x8000) == 0) {
                    DAT_10d8_4e92 =
                         (undefined2 *)
                         *(undefined2 *)
                          (iVar11 * 5 +
                           *(int *)*(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar3) + 0x2b
                          );
                    if (DAT_10d8_4e92 != (undefined2 *)0x0) {
                      unaff_CS = (int *)0x10c8;
                      iVar4 = FUN_10c8_0cae(DAT_10d8_4e92);
                      if (iVar4 == -1) {
                        if (DAT_10d8_423c == 0) {
                          unaff_CS = (int *)0x32f0;
                          SHOWCURSOR(0x10c8,1);
                        }
                        SETCAPTURE(unaff_CS,(int *)local_8);
                        DAT_10d8_4fd4 =
                             FUN_1050_1212(((undefined1 *)*DAT_10d8_4e92)[1],
                                           *(undefined1 *)*DAT_10d8_4e92);
                        unaff_CS = (int *)0x32f0;
                        SETCURSOR(0x1050,DAT_10d8_4fd4);
                        DAT_10d8_0098 = 4;
                        DAT_10d8_0784 = iVar11;
                        local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                      }
                      else {
                        DAT_10d8_4e92 = (undefined2 *)0x0;
                        DAT_10d8_0782 = -1;
                        local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                      }
                    }
                  }
                  else {
                    local_1c = 0;
                    local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                    if (((DAT_10d8_4e92 == (undefined2 *)0x0) &&
                        (local_12 = CONCAT22(local_12._2_2_,(int *)local_12),
                        *(int *)(iVar3 + 0x4c73) != -1)) &&
                       (local_16 = *(int *)(*(int *)(iVar3 + 0x4c73) * 5 +
                                            *(int *)*(undefined2 *)
                                                     ((int)(undefined2 *)&DAT_10d8_4c75 + iVar3) +
                                           0x2b),
                       local_12 = CONCAT22(local_12._2_2_,(int *)local_12), local_16 != 0)) {
                      uVar13 = *puVar12;
                      GETCLIENTRECT(0x32f0,local_54,unaff_SS);
                      if (DAT_10d8_04d2 != -1) {
                        local_1c = (-(uint)((((undefined1 *)&DAT_10d8_4c71)[iVar3] & 1) == 0) & 1) +
                                   1;
                      }
                      local_12 = FUN_10d0_0eda(local_1c,local_16);
                      local_a = (int *)((int)local_12 + DAT_10d8_4238);
                      local_c = (undefined2 *)((int)((ulong)local_12 >> 0x10) + DAT_10d8_423a);
                      uVar14 = *puVar12;
                      iVar11 = GETWINDOWWORD(0x10d0,2);
                      local_e = (int *)-((uint)*(byte *)(iVar3 + 0x4c70) * iVar11 -
                                        *(int *)(iVar3 + 0x4c73));
                      local_1a = ((int)local_e % (int)(uint)*(byte *)(iVar3 + 0x4c70)) * 0x50;
                      local_18 = ((int)local_e / (int)(uint)*(byte *)(iVar3 + 0x4c70)) * 0x50;
                      if (local_50 < (uint)(local_1a + (int)local_a)) {
                        local_1a = local_50 - (int)local_a;
                      }
                      iVar11 = local_18;
                      if (local_4e < (uint)(local_18 + (int)local_c)) {
                        iVar11 = local_4e - (int)local_c;
                      }
                      unaff_CS = (int *)0x32f0;
                      DAT_10d8_4fd0 =
                           CREATEWINDOW(0x32f0,0,0,DAT_10d8_3d38,0,*puVar12,local_c,local_a,iVar11,
                                        local_1a,0,0x5680,0,0,0xfc,0x10d8,uVar14);
                      if (DAT_10d8_4fd0 != 0) {
                        BRINGWINDOWTOTOP(0x32f0,DAT_10d8_4fd0,uVar13);
                        unaff_CS = (int *)0x32f0;
                        SETFOCUS(0x32f0,DAT_10d8_4fd0);
                      }
                    }
                  }
                }
                else if (bVar2 == 0x1b) {
                  unaff_CS = (int *)0x1020;
                  FUN_1020_04a4(0x34);
                  local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                }
                else if (bVar2 == 0x21) {
                  if ((int)local_8._2_2_ + -1 <= iVar11) {
                    iVar6 = iVar11 + (1 - (int)local_8._2_2_);
                    local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                  }
                }
                else {
                  if (bVar2 != 0x22) goto switchD_10c0_0029_caseD_3;
                  local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                  if ((int)local_8._2_2_ + iVar11 + 1 < (int)piVar8) {
                    iVar11 = (int)local_8._2_2_ + iVar11 + 1;
                    goto LAB_10c0_0aa2;
                  }
                }
              }
              else if (bVar2 == 0x24) {
                local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                if ((int)local_8._2_2_ + 1 <= iVar11) {
                  iVar6 = iVar11 - ((int)local_8._2_2_ + 1);
                  local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                }
              }
              else if (bVar2 == 0x25) {
                local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                if (iVar11 != 0) {
                  iVar6 = iVar11 + -1;
                  local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                }
              }
              else if (bVar2 == 0x26) {
                local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                if ((int)local_8._2_2_ <= iVar11) {
                  iVar6 = iVar11 - (int)local_8._2_2_;
                  local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                }
              }
              else if (bVar2 == 0x27) {
                iVar11 = iVar11 + 1;
                local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                if (iVar11 < (int)piVar8) {
LAB_10c0_0aa2:
                  iVar6 = iVar11;
                  local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                }
              }
              else {
                if (bVar2 != 0x28) goto switchD_10c0_0029_caseD_3;
                local_12 = CONCAT22(local_12._2_2_,(int *)local_12);
                if ((int)local_8._2_2_ + iVar11 < (int)piVar8) {
                  iVar11 = (int)local_8._2_2_ + iVar11;
                  goto LAB_10c0_0aa2;
                }
              }
              goto LAB_10c0_0b16;
            }
          }
        }
        else {
          if (param_3 == 0xd) {
            param_2 = &local_20;
            param_5 = unaff_SS;
            GETCURSORPOS();
            SCREENTOCLIENT(0x32f0,&local_20,unaff_SS);
            goto LAB_10c0_0579;
          }
          if (param_3 == 0x1b) {
            FUN_10c8_194a();
            return;
          }
          if ((5 < param_3 - 0x1b) && (param_3 - 0x21 < 8)) {
            GETCURSORPOS();
            FUN_10c8_1994(&local_20,param_3);
            goto LAB_10c0_05a4;
          }
        }
      }
      else {
        if (param_4 == 0x102) {
          if (DAT_10d8_4e92 != (undefined2 *)0x0) {
            GETCURSORPOS();
            FUN_10c8_1a2a(&local_24,param_3);
            local_1e = local_22;
            local_20 = local_24;
LAB_10c0_05a4:
            SETCURSORPOS(0x10c8,local_1e,local_20);
            return;
          }
          if (DAT_10d8_4a1a != -1) {
            iVar11 = FUN_1020_0000(param_3);
            if (iVar11 < 1) {
              return;
            }
            if (7 < iVar11 + -1) {
              return;
            }
            unaff_CS = (int *)0x10c0;
            param_3 = *(uint *)(iVar11 * 2 + 0xe74);
            goto LAB_10c0_07f0;
          }
          iVar11 = FUN_1020_0000(param_3);
          if (iVar11 < 1) {
            return;
          }
          if (9 < iVar11 + -1) {
            return;
          }
          DAT_10d8_425c = (int)*(char *)((int)*(char *)(iVar11 + 0xefd) + DAT_10d8_425c * 8 + 0xe86)
          ;
          if ((int *)DAT_10d8_425c == piVar8) {
            return;
          }
LAB_10c0_0785:
          FUN_10c8_0c78(piVar8);
          uVar13 = 0x10c8;
          FUN_10c8_0c78(DAT_10d8_425c);
          goto LAB_10c0_0796;
        }
        if (param_4 == 0x200) {
          local_28 = param_1;
          local_26 = param_2;
          CLIENTTOSCREEN(unaff_CS,&local_28,unaff_SS);
          FUN_10c8_0d28(local_28,local_26);
          return;
        }
      }
    }
    else {
      if (param_4 == 0x202) {
        unaff_CS = param_1;
        if (DAT_10d8_0098 != 4) {
          return;
        }
LAB_10c0_0579:
        FUN_10c8_0ed2(unaff_CS,param_2,param_5);
        return;
      }
      if (param_4 == 0x203) {
        iVar11 = ISICONIC();
        unaff_CS = (int *)0x32f0;
        if (iVar11 == 0) {
          if (7 < DAT_10d8_4dc2) {
            FUN_1040_1d70(0,0x157,0x404,param_5);
            return;
          }
          local_30 = param_1;
          local_2e = param_2;
          iVar11 = FUN_10c8_0c30(param_1,param_2);
          if (iVar11 == -1) {
            return;
          }
          piVar8 = (int *)*(int *)(*DAT_10d8_4ef0 + iVar11 * 5 + 0x2b);
          if (piVar8 == (int *)0x0) {
            return;
          }
          if ((*(byte *)(*piVar8 + 9) & 0x80) == 0) {
            return;
          }
          in_stack_0000fe36 = FUN_10c8_0cae(piVar8);
          if (in_stack_0000fe36 == -1) {
            FUN_1060_0808(0,0,local_1bc,piVar8);
            FUN_10d0_0298(0,piVar8,local_1bc);
            FUN_10d0_0000();
            return;
          }
          goto LAB_10c0_0500;
        }
      }
      else if (param_4 == 0x204) {
        local_34 = param_1;
        local_32 = param_2;
        local_c = (undefined2 *)0x0;
        if (DAT_10d8_0098 != 0) {
          return;
        }
        iVar11 = FUN_10c8_0c30(param_1,param_2);
        if (iVar11 == -1) {
          return;
        }
        FUN_10c8_087c(0xffff);
        local_a = (int *)*(int *)(*DAT_10d8_4ef0 + iVar11 * 5 + 0x2b);
        if (local_a == (int *)0x0) {
          return;
        }
        piVar8 = DAT_10d8_4e8e;
        GETCLIENTRECT(0x10c8,local_5c,unaff_SS);
        if (DAT_10d8_04d2 != -1) {
          local_c = (undefined2 *)0x2;
        }
        local_8 = (int *)FUN_10d0_0eda(local_c,local_a);
        iVar11 = (int)local_8 + DAT_10d8_4238;
        puVar12 = (undefined2 *)((int)((ulong)local_8 >> 0x10) + DAT_10d8_423a);
        local_e = local_34;
        if (local_58 < (uint)((int)local_34 + iVar11)) {
          local_e = (int *)(local_58 - iVar11);
        }
        if (puVar12 < local_32) {
          puVar7 = (undefined2 *)((int)local_32 - (int)puVar12);
        }
        else {
          puVar7 = local_32 + 8;
        }
        DAT_10d8_4fd0 =
             CREATEWINDOW(0x10d0,0,0,DAT_10d8_3d38,0,param_5,puVar12,iVar11,puVar7,local_e,0,0x5680,
                          0,0,0xfc,0x10d8,piVar8);
        if (DAT_10d8_4fd0 == 0) {
          return;
        }
        BRINGWINDOWTOTOP(0x32f0,DAT_10d8_4fd0);
        SETCAPTURE(0x32f0,DAT_10d8_4fd0);
        DAT_10d8_0098 = 5;
        return;
      }
    }
    goto switchD_10c0_0029_caseD_3;
  }
  unaff_CS = (int *)0x10c0;
  switch(param_4) {
  case 1:
    DAT_10d8_4e8e = param_5;
    puVar12 = (undefined2 *)&DAT_10d8_4c66;
    for (iVar11 = 0x88; iVar11 != 0; iVar11 = iVar11 + -1) {
      puVar1 = puVar12;
      puVar12 = (undefined2 *)((int)puVar12 + 1);
      *(undefined1 *)puVar1 = 0;
    }
    piVar8 = (int *)*param_1;
    DAT_10d8_4dc2 = 0;
    uVar13 = DAT_10d8_3d38;
    DAT_10d8_4dea = LOADCURSOR(0x10c0,1,0);
    if (DAT_10d8_3d94 == 0) {
      FUN_10d0_0782(uVar13);
    }
    if (((piVar8 == (int *)0x0) || (piVar8[1] != DAT_10d8_422e)) || (piVar8[2] != DAT_10d8_4230)) {
      FUN_10d0_0298(1,0,DAT_10d8_0788);
      FUN_10c8_0df2();
      iVar11 = *(int *)(*DAT_10d8_4ef0 + 0x6c);
      if (iVar11 != 0) {
        FUN_1060_0808(0,0,local_11c,iVar11);
        FUN_10d0_0298(0,iVar11,local_11c);
      }
      DAT_10d8_4a1a = -1;
      DAT_10d8_0824 = 1;
    }
    else {
      piVar9 = piVar8 + 3;
      local_12._2_2_ = 0;
      if (0 < *piVar8) {
        local_c = (undefined2 *)&DAT_10d8_4c66;
        local_12._0_2_ = piVar8;
        local_a = piVar9;
        do {
          if (piVar9[4] == -1) {
            FUN_10d0_0298(1,0,DAT_10d8_0788);
            uVar13 = 0x10c8;
            FUN_10c8_0df2();
          }
          else {
            local_e = (int *)0x0;
            local_8._0_2_ = DAT_10d8_4ef0;
            if (piVar9[4] != -1) {
              local_8._2_2_ = piVar9 + 4;
              piVar8 = local_8._2_2_;
              do {
                piVar10 = piVar8 + 1;
                local_8._0_2_ = (int *)*(undefined2 *)(*piVar8 * 5 + *(int *)local_8 + 0x2b);
                piVar8 = piVar10;
                local_a = piVar9;
              } while (*piVar10 != -1);
            }
            FUN_1060_0808(0,0,local_cc,(int *)local_8);
            uVar13 = 0x10d0;
            FUN_10d0_0298(0,(int *)local_8,local_cc);
          }
          MOVEWINDOW(uVar13,0,piVar9[3],piVar9[2],piVar9[1],*piVar9);
          FUN_10c8_0958(*local_c);
          local_c = (undefined2 *)((int)local_c + 0x11);
          piVar9 = piVar9 + 0xc;
          local_12._2_2_ = local_12._2_2_ + 1;
        } while (local_12._2_2_ < *(int *)local_12);
      }
      DAT_10d8_0824 = 2;
    }
    break;
  case 2:
    DAT_10d8_4e8e = (int *)0x0;
  default:
switchD_10c0_0029_caseD_3:
    DEFWINDOWPROC(unaff_CS,param_1,param_2,param_3,param_4);
    break;
  case 5:
    FUN_10d0_0830();
    if (DAT_10d8_0824 == 1) {
      local_8._2_2_ = (int *)CONCAT11((undefined1)DAT_10d8_0786,local_8._2_1_);
      DAT_10d8_0786 = 1;
    }
    else if (DAT_10d8_0824 == 2) {
      local_8._2_2_ = (int *)CONCAT11((undefined1)DAT_10d8_0786,local_8._2_1_);
      DAT_10d8_0786 = 0;
    }
    FUN_10d0_0000();
    if (DAT_10d8_0824 != 0) {
      DAT_10d8_0786 = (uint)local_8._2_2_ >> 8;
      DAT_10d8_0824 = 0;
    }
    break;
  case 7:
  case 8:
    FUN_10c8_0c78(DAT_10d8_425c);
  }
  return;
}


