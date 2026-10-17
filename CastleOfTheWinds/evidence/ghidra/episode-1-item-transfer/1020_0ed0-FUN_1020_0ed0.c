// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0ed0; signature and types are provisional.
// Calls: [FUN_1058_19e0, FUN_1068_1422, FUN_1058_0bb0, FUN_1088_0196, FUN_1020_1b86, FUN_1088_0b2e, FUN_1028_04c4, FUN_1058_0314, USER::GETWINDOWWORD, FUN_1020_0cac, FUN_1020_087a, FUN_1068_0162, FUN_1028_09dc, FUN_1038_1000, FUN_1070_2c6a, USER::RELEASECAPTURE, FUN_1028_08fa, FUN_1060_4d72, FUN_1020_0a04, FUN_1058_176a, FUN_1028_07d0, USER::SHOWCURSOR, KERNEL::FREEPROCINSTANCE, FUN_1088_0250, FUN_1068_14de, FUN_1088_1a74, FUN_1068_134c, FUN_1020_0bb4, FUN_1068_06d4, FUN_1020_0c76, FUN_1068_1834, FUN_1058_16e4, FUN_1058_1d72, USER::SETCURSOR, KERNEL::MAKEPROCINSTANCE, FUN_1068_1956, USER::SCREENTOCLIENT, FUN_1060_0000, FUN_1058_10b8, FUN_1058_16b6, USER::DIALOGBOX, FUN_1020_1b56, FUN_1068_179a, FUN_1020_0b5e, FUN_1078_0808, FUN_1088_1a2a, USER::INVALIDATERECT, FUN_1070_2a9c, FUN_1020_0c2e, FUN_1020_0cea, USER::MESSAGEBOX, FUN_1068_1d74, FUN_1068_0066, USER::CLIENTTOSCREEN, FUN_1068_0614, USER::GETACTIVEWINDOW]
// Callers: [INVENTORYWNDPROC, OBJLISTWNDPROC]

/* WARNING: Removing unreachable block (ram,0x102013e8) */
/* WARNING: Removing unreachable block (ram,0x102012ef) */

void __stdcall16far FUN_1020_0ed0(undefined2 param_1,undefined2 param_2,int param_3)

{
  uint *puVar1;
  int *piVar2;
  char *pcVar3;
  ulong uVar4;
  byte bVar5;
  uint uVar6;
  uint uVar7;
  int iVar8;
  int unaff_BP;
  int iVar9;
  int *piVar10;
  int *piVar11;
  undefined2 unaff_CS;
  undefined2 uVar12;
  undefined2 uVar13;
  undefined2 unaff_SS;
  long lVar14;
  undefined4 uVar15;
  undefined2 uVar16;
  char *pcVar17;
  undefined1 local_f4 [128];
  undefined1 local_74 [64];
  undefined4 local_34;
  uint local_30;
  undefined2 local_2e;
  undefined2 local_2c;
  undefined2 local_2a;
  undefined2 local_28;
  int local_26;
  undefined4 local_24;
  int local_20;
  int local_1e;
  int local_1c;
  uint local_1a;
  int local_18;
  int local_16;
  int *local_14;
  int local_10;
  undefined1 *local_e;
  int *local_c;
  int local_a;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar9 = -1;
  local_c = (int *)0x0;
  local_34._2_2_ = 0;
  local_34._0_2_ = 0;
  local_24._2_2_ = 0;
  local_24._0_2_ = 0;
  local_10 = 1;
  local_1e = 0;
  local_20 = 0;
  local_30 = 0;
  local_1a = (uint)(param_3 == DAT_10f8_4d88);
  if (local_1a == 0) {
    uVar13 = 0x2cf0;
    local_16 = GETWINDOWWORD(unaff_CS,0);
    local_e = (undefined1 *)&DAT_10f8_4b60 + local_16 * 0x11;
    local_14 = (int *)*(undefined2 *)((int)(undefined2 *)&DAT_10f8_4b6f + local_16 * 0x11);
  }
  else {
    local_16 = -1;
    local_e = (undefined1 *)0x0;
    local_14 = DAT_10f8_4dea;
    uVar13 = unaff_CS;
  }
  DAT_10f8_0098 = 0;
  uVar12 = uVar13;
  if (DAT_10f8_4136 == 0) {
    uVar12 = 0x2cf0;
    SHOWCURSOR(uVar13,0);
  }
  RELEASECAPTURE(uVar12);
  SETCURSOR(0x2cf0,DAT_10f8_3d72);
  local_2e = param_1;
  local_2c = param_2;
  local_2a = param_1;
  local_28 = param_2;
  CLIENTTOSCREEN(0x2cf0,&local_2e,unaff_SS);
  CLIENTTOSCREEN(0x2cf0,&local_2a,unaff_SS);
  uVar13 = 0x2cf0;
  SCREENTOCLIENT(0x2cf0,&local_2e,unaff_SS);
  local_18 = FUN_1020_0b5e(local_2e,local_2c);
  if (((local_18 == -1) && (iVar9 = FUN_1020_0c2e(local_2e,local_2c), iVar9 != -1)) &&
     (piVar11 = (int *)*(undefined2 *)(*DAT_10f8_4dea + iVar9 * 5 + 0x2b), piVar11 != (int *)0x0)) {
    pcVar3 = (char *)*DAT_10f8_4d8c;
    local_c = piVar11;
    if (((((*(byte *)(*piVar11 + 9) & 0x80) == 0) || (piVar11 == DAT_10f8_4d8c)) ||
        (*(char *)*piVar11 == '\x0f')) ||
       (((((char *)*piVar11)[1] == '\r' && (*pcVar3 != '\x12')) &&
        ((*pcVar3 != '\x10' || (pcVar3[1] != '\r')))))) {
      iVar9 = -1;
    }
    else {
      local_20 = 1;
      local_30 = (uint)(iVar9 == 0xe);
    }
  }
  if ((local_18 == -1) && (iVar9 == -1)) {
    DAT_10f8_01c6 = 0xffff;
    DAT_10f8_01c8 = 0xffff;
    DAT_10f8_4d8c = (int *)0x0;
    DAT_10f8_4ebc = 0;
    return;
  }
  if (iVar9 == -1) {
    iVar9 = local_18 * 0x11;
    piVar10 = (int *)((undefined1 *)&DAT_10f8_4b60 + iVar9);
    local_1c = *piVar10;
    piVar11 = (int *)*(undefined2 *)((int)(undefined2 *)&DAT_10f8_4b6f + iVar9);
    if (((piVar11 == (int *)0x0) && (DAT_10f8_05ae != 2)) && (DAT_10f8_05ae != 3)) {
      uVar13 = 0x1028;
      piVar11 = (int *)FUN_1028_07d0(DAT_10f8_4d1d,DAT_10f8_4d1c);
      *(undefined2 *)((int)(undefined2 *)&DAT_10f8_4b6f + iVar9) = piVar11;
      if (piVar11 == (int *)0x0) {
        DAT_10f8_01c6 = 0xffff;
        DAT_10f8_01c8 = 0xffff;
        DAT_10f8_4d8c = (int *)0x0;
        DAT_10f8_4ebc = 0;
        return;
      }
    }
    uVar12 = 0x2cf0;
    SCREENTOCLIENT(uVar13,&local_2a,unaff_SS);
    local_a = FUN_1020_0bb4(local_2a,local_28,local_1c);
    if ((local_16 == local_18) && (DAT_10f8_01c8 == local_a)) {
      DAT_10f8_01c6 = 0xffff;
      DAT_10f8_01c8 = 0xffff;
      DAT_10f8_4d8c = (int *)0x0;
      DAT_10f8_4ebc = 0;
      return;
    }
    if ((*(byte *)(*piVar11 + 9) & 0x40) == 0) {
      local_a = -1;
    }
    if (((*(char *)*piVar11 == '\x10') && (((char *)*piVar11)[1] == '\r')) &&
       (*(char *)*DAT_10f8_4d8c == '\x12')) {
      local_30 = 1;
    }
    local_26 = 100;
  }
  else {
    local_1c = DAT_10f8_4d88;
    if (local_20 == 0) {
      local_c = DAT_10f8_4dea;
      local_a = iVar9;
      iVar9 = FUN_1068_0614(0,iVar9,*DAT_10f8_4d8c,*DAT_10f8_4dea);
      uVar12 = 0x1068;
      if (iVar9 == 0) {
        DAT_10f8_01c6 = 0xffff;
        DAT_10f8_01c8 = 0xffff;
        DAT_10f8_4d8c = (int *)0x0;
        DAT_10f8_4ebc = 0;
        return;
      }
    }
    else {
      local_a = -1;
      uVar12 = uVar13;
    }
    piVar10 = (int *)0x0;
    local_26 = (-(uint)(local_1a == 0) & 0x32) + 0x32;
    piVar11 = local_c;
  }
  local_8._2_2_ = piVar10;
  if ((local_1a == 0) || ((*(byte *)(*DAT_10f8_4d8c + 9) & 6) != 4)) {
LAB_1020_118c:
    if ((((*(byte *)(*DAT_10f8_4d8c + 9) & 0x80) == 0) || (piVar11 == (int *)0x0)) ||
       (iVar9 = FUN_1020_0cea(piVar11,DAT_10f8_4d8c), iVar9 == 0)) {
      local_c = piVar11;
      if ((*(byte *)(*DAT_10f8_4d8c + 9) & 8) != 0) {
        uVar13 = 0x1030;
        lVar14 = MAKEPROCINSTANCE(uVar12,DAT_10f8_3d28,0x23b0);
        local_10 = (int)((ulong)lVar14 >> 0x10);
        if (lVar14 != 0) {
          DAT_10f8_3d66 = DAT_10f8_4d8c;
          if ((*(char *)*local_14 == '\x10') && (*(char *)(*local_14 + 1) == '\r')) {
            DAT_10f8_3d68 = 1;
          }
          else {
            DAT_10f8_3d68 = 0;
          }
          DAT_10f8_3d6a = local_14;
          uVar16 = 0x137;
          uVar12 = 0x2cf0;
          uVar13 = GETACTIVEWINDOW(0x2cf0,0x137,0,DAT_10f8_3d28,uVar13);
          DAT_10f8_4d8c = (int *)DIALOGBOX(0x2cf0,(int)lVar14,local_10,uVar13,uVar12,uVar16);
          FREEPROCINSTANCE(0x2cf0,(int)lVar14);
        }
        if (DAT_10f8_4d8c == (int *)0x0) {
          DAT_10f8_01c6 = 0xffff;
          DAT_10f8_01c8 = 0xffff;
          DAT_10f8_4d8c = (int *)0x0;
          DAT_10f8_4ebc = 0;
          return;
        }
        local_10 = DAT_10f8_3d68;
      }
      uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
      if (local_16 != local_18) {
        if (((DAT_10f8_05ae == 2) && (local_8._2_2_ != (int *)0x0)) &&
           ((*(byte *)((int)local_8._2_2_ + 0xb) & 1) != 0)) {
          local_8 = FUN_1088_0250(((undefined1 *)*DAT_10f8_4d8c)[1],*(undefined1 *)*DAT_10f8_4d8c);
          FUN_1060_0000(local_74,0x24f);
          FUN_1060_4d72(0,0x250,local_8._2_2_,(undefined2)local_8,0x26d,0x38,local_f4);
          iVar9 = DAT_10f8_4d88;
          uVar15 = MESSAGEBOX(0x1060,0x24,local_74,unaff_SS,local_f4,unaff_SS);
          iVar8 = (int)((ulong)uVar15 >> 0x10);
          if ((int)uVar15 == 7) {
            DAT_10f8_01c6 = 0xffff;
            DAT_10f8_01c8 = 0xffff;
            DAT_10f8_4d8c = (int *)0x0;
            DAT_10f8_4ebc = 0;
            return;
          }
          uVar6 = FUN_1058_16b6(iVar9);
          iVar9 = iVar8;
          uVar7 = FUN_1058_16e4();
          if (local_8 <= CONCAT22(iVar8 + iVar9 + (uint)CARRY2(uVar6,uVar7),uVar6 + uVar7)) {
            FUN_1058_176a(local_8);
            FUN_1020_1b86();
            FUN_1068_1956(3,*DAT_10f8_4d8c);
            FUN_1028_04c4();
            FUN_1028_08fa();
            DAT_10f8_01c6 = 0xffff;
            DAT_10f8_01c8 = 0xffff;
            DAT_10f8_4d8c = (int *)0x0;
            DAT_10f8_4ebc = 0;
            return;
          }
LAB_1020_12f4:
          FUN_1060_0000(local_f4,599);
          MESSAGEBOX(0x1060,0x30,local_74,unaff_SS,local_f4,unaff_SS);
          DAT_10f8_01c6 = 0xffff;
          DAT_10f8_01c8 = 0xffff;
          DAT_10f8_4d8c = (int *)0x0;
          DAT_10f8_4ebc = 0;
          return;
        }
        local_8 = CONCAT22(local_8._2_2_,(undefined2)local_8);
        uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
        local_24 = CONCAT22(local_24._2_2_,(undefined2)local_24);
        if (DAT_10f8_05ae != -1) {
          if ((local_e == (undefined1 *)0x0) || ((local_e[0xb] & 1) == 0)) {
            local_8 = CONCAT22(local_8._2_2_,(undefined2)local_8);
            uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
            local_24 = CONCAT22(local_24._2_2_,(undefined2)local_24);
            if ((local_8._2_2_ != (int *)0x0) &&
               (local_8 = CONCAT22(local_8._2_2_,(undefined2)local_8),
               uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34),
               local_24 = CONCAT22(local_24._2_2_,(undefined2)local_24),
               (*(byte *)((int)local_8._2_2_ + 0xb) & 1) != 0)) {
              pcVar3 = (char *)*DAT_10f8_4d8c;
              iVar9 = FUN_1088_0b2e(((undefined1 *)*DAT_10f8_4d8c)[1],*(undefined1 *)*DAT_10f8_4d8c)
              ;
              if (iVar9 == 0) {
                uVar13 = 0x271;
              }
              else if (((pcVar3[9] & 0x80U) == 0) ||
                      (iVar9 = FUN_1068_1d74(DAT_10f8_4d8c), iVar9 != 0)) {
                if (DAT_10f8_05ae == 3) {
LAB_1020_1500:
                  local_8 = FUN_1070_2a9c(pcVar3);
                  FUN_1060_0000(local_74,0x270);
                  FUN_1060_4d72(0,0x272,local_8._2_2_,(undefined2)local_8,0x26e,0x38,local_f4);
                  iVar9 = MESSAGEBOX(0x1060,0x24,local_74,unaff_SS,local_f4,unaff_SS);
                  if (iVar9 == 7) {
                    DAT_10f8_01c6 = 0xffff;
                    DAT_10f8_01c8 = 0xffff;
                    DAT_10f8_4d8c = (int *)0x0;
                    DAT_10f8_4ebc = 0;
                    return;
                  }
                  local_24 = local_8;
                  if ((pcVar3[9] & 1U) == 0) {
                    if ((((*pcVar3 == '\x02') || (*pcVar3 == '\x01')) ||
                        ((*pcVar3 == '\x03' && (pcVar3[1] == '\0')))) ||
                       ((*pcVar3 == '\x04' && (pcVar3[1] == '\0')))) {
                      iVar9 = FUN_1068_1956(0,pcVar3);
                      if (iVar9 != 0) goto LAB_1020_15cd;
                    }
                    FUN_1068_1956(3,pcVar3);
                    FUN_1078_0808(0,1,local_f4,DAT_10f8_4d8c);
                    MESSAGEBOX(0x1078,0,local_74,unaff_SS,local_f4,unaff_SS);
                  }
LAB_1020_15cd:
                  if (((((DAT_10f8_05ae == 3) || (pcVar3[1] == '\0')) || ((pcVar3[9] & 6U) == 4)) ||
                      (*(int *)(pcVar3 + 4) == 0 && *(int *)(pcVar3 + 2) == 0)) &&
                     (local_1e = 1, DAT_10f8_05ae != 3)) {
                    bVar5 = (byte)*(undefined2 *)(DAT_10f8_05ae * 0xe + 0x52a);
                    puVar1 = (uint *)(DAT_10f8_05ae * 0xe + 0x52a);
                    *puVar1 = *puVar1 ^ (byte)(bVar5 + 1 ^ bVar5) & 7;
                  }
                  if (((DAT_10f8_05ae != 3) && ((pcVar3[8] & 0x20U) != 0)) &&
                     ((*(uint *)(pcVar3 + 0xe) & 0xfffc) < 0x14)) {
                    if (*pcVar3 == '\x03') {
                      uVar13 = 8;
                    }
                    else {
                      uVar13 = 3;
                    }
                    pcVar17 = pcVar3;
                    iVar9 = FUN_1058_0314(uVar13);
                    iVar9 = FUN_1070_2c6a(0,iVar9 + 2,pcVar17);
                    if (iVar9 == 0) {
                      local_1e = 1;
                    }
                  }
                  uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
                  if ((pcVar3[9] & 0x80U) != 0) {
                    FUN_1028_09dc(DAT_10f8_4d8c);
                    uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
                  }
                  goto LAB_1020_13fc;
                }
                if (((pcVar3[9] & 1U) == 0) && (iVar9 = FUN_1068_1956(0,pcVar3), iVar9 == 0)) {
                  if ((*(byte *)(DAT_10f8_05ae * 0xe + 0x52a) & 7) < 4) goto LAB_1020_1500;
                  uVar13 = 0x3f2;
                }
                else {
                  if ((*(int *)(pcVar3 + 4) != 0 || *(int *)(pcVar3 + 2) != 0) &&
                     ((pcVar3[9] & 6U) != 4)) goto LAB_1020_1500;
                  uVar13 = 0x277;
                }
              }
              else {
                uVar13 = 0x371;
              }
              uVar16 = 0x270;
              uVar12 = 0x30;
              goto LAB_1020_1182;
            }
          }
          else {
            local_8 = FUN_1088_1a74(*(undefined2 *)(*DAT_10f8_4d8c + 2),
                                    *(undefined2 *)(*DAT_10f8_4d8c + 4));
            FUN_1060_0000(local_74,0x26f);
            FUN_1060_4d72(0,0x272,local_8._2_2_,(undefined2)local_8,0x26d,0x38,local_f4);
            iVar9 = DAT_10f8_4d88;
            uVar15 = MESSAGEBOX(0x1060,0x24,local_74,unaff_SS,local_f4,unaff_SS);
            iVar8 = (int)((ulong)uVar15 >> 0x10);
            if ((int)uVar15 == 7) {
              DAT_10f8_01c6 = 0xffff;
              DAT_10f8_01c8 = 0xffff;
              DAT_10f8_4d8c = (int *)0x0;
              DAT_10f8_4ebc = 0;
              return;
            }
            uVar6 = FUN_1058_16b6(iVar9);
            iVar9 = iVar8;
            uVar7 = FUN_1058_16e4();
            uVar4 = local_8;
            if (CONCAT22(iVar8 + iVar9 + (uint)CARRY2(uVar6,uVar7),uVar6 + uVar7) < local_8)
            goto LAB_1020_12f4;
          }
        }
      }
LAB_1020_13fc:
      local_34 = uVar4;
      if (local_10 != 0) {
        FUN_1068_06d4(DAT_10f8_01c6,local_14,DAT_10f8_4d8c);
      }
      if (local_30 == 0) {
        if (local_1e == 0) {
          iVar9 = FUN_1068_0162(local_14 != local_c,local_a,local_c,DAT_10f8_4d8c);
          if (iVar9 == 0) goto LAB_1020_16a4;
        }
        if (local_34 != 0) {
          FUN_1058_176a(local_34);
          FUN_1068_1956(2,*DAT_10f8_4d8c);
        }
        if (local_24 != 0) {
          FUN_1058_19e0(local_24);
        }
        if ((((local_1a == 0) && ((local_e[0xb] & 1) != 0)) && (DAT_10f8_05ae == -1)) &&
           (*(int *)(*local_14 + 0x24) == 0)) {
          iVar9 = ((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3;
          local_8._2_2_ = (int *)(uint)*(byte *)(iVar9 + 0xce4);
          iVar8 = FUN_1088_1a2a(*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[(int)local_8._2_2_]);
          if (iVar8 != 0) {
            FUN_1088_0196(local_8._2_2_);
            *(undefined1 *)(iVar9 + 0xce4) = 0;
            *(undefined2 *)(local_e + 0xf) = 0;
          }
        }
        if (local_1a != 0) {
          FUN_1068_1422(DAT_10f8_01c6,DAT_10f8_4d8c);
        }
        if (DAT_10f8_4dea == local_c) {
          FUN_1068_134c(local_a,DAT_10f8_4d8c);
        }
      }
      else {
        if (*(char *)*DAT_10f8_4d8c == '\x12') {
          iVar9 = FUN_1068_179a(local_c,DAT_10f8_4d8c);
          if (iVar9 != 0) {
            FUN_1068_0066(DAT_10f8_4d8c);
            DAT_10f8_4d8c = (int *)0x0;
            goto LAB_1020_179f;
          }
        }
        else {
          FUN_1068_1834(local_c,DAT_10f8_4d8c);
        }
LAB_1020_16a4:
        iVar9 = DAT_10f8_01c6;
        if ((local_1a == 0) && (iVar9 = DAT_10f8_01c8, (*(byte *)(*local_14 + 9) & 0x40) == 0)) {
          iVar9 = -1;
        }
        FUN_1068_0162(0,iVar9,local_14,DAT_10f8_4d8c);
      }
LAB_1020_179f:
      uVar13 = 0x1028;
      FUN_1028_04c4();
      if ((*(char *)*DAT_10f8_4d8c == '\x10') && (*(char *)(*DAT_10f8_4d8c + 1) == '\r')) {
        iVar9 = FUN_1020_0cac(DAT_10f8_4d8c);
        if (iVar9 != -1) {
          uVar13 = 0x2cf0;
          INVALIDATERECT(0x1028,0,0,0,*(undefined2 *)((undefined1 *)&DAT_10f8_4b60 + iVar9 * 0x11));
        }
      }
      iVar8 = local_a;
      iVar9 = local_18;
      uVar12 = uVar13;
      if (local_20 == 0) {
        if (DAT_10f8_4d88 == local_1c) {
          DAT_10f8_4156 = local_a;
          FUN_1020_087a(0xffff);
          FUN_1020_0c76(iVar8);
        }
        else {
          FUN_1020_087a(local_18);
          uVar12 = 0x2cf0;
          INVALIDATERECT(uVar13,1,0,0,local_1c);
          FUN_1020_0a04(0,local_1c);
          piVar11 = (int *)(iVar9 * 0x11 + 0x4b6d);
          if (*piVar11 == -1) {
            *piVar11 = 0;
          }
        }
      }
      else {
        iVar9 = FUN_1020_0cac(local_c);
        if (iVar9 != -1) {
          INVALIDATERECT(uVar13,0,0,0,*(undefined2 *)((undefined1 *)&DAT_10f8_4b60 + iVar9 * 0x11));
          uVar12 = 0x2cf0;
        }
      }
      if (local_1a == 0) {
        INVALIDATERECT(uVar12,1,0,0,param_3);
        FUN_1020_0a04(0,param_3);
        if ((*(int *)(local_e + 0xf) == 0) || (*(int *)(*local_14 + 0x24) == 0)) {
          *(undefined2 *)(local_16 * 0x11 + 0x4b6d) = 0xffff;
        }
        else {
          piVar11 = (int *)(local_16 * 0x11 + 0x4b6d);
          if (*(int *)(*local_14 + 0x24) <= *piVar11) {
            piVar2 = piVar11;
            *piVar2 = *piVar2 + -1;
          }
        }
        DAT_10f8_01c8 = -1;
      }
      else {
        FUN_1020_0c76(DAT_10f8_01c6);
      }
      FUN_1020_1b56();
      if (DAT_10f8_4d8c != (int *)0x0) {
        if (local_1e != 0) {
          FUN_1068_0066(DAT_10f8_4d8c);
        }
        DAT_10f8_4d8c = (int *)0x0;
      }
      DAT_10f8_4ebc = 0;
      DAT_10f8_01c6 = 0xffff;
      uVar13 = FUN_1058_10b8(local_26,0);
      FUN_1058_0bb0(0,uVar13);
      iVar9 = FUN_1038_1000();
      if (iVar9 != 0) {
        FUN_1058_1d72(0x30,0x15b,0x3f8,DAT_10f8_4d88);
        return;
      }
      return;
    }
    uVar13 = 0x2e4;
  }
  else {
    uVar12 = 0x1068;
    iVar9 = FUN_1068_14de(DAT_10f8_01c6,DAT_10f8_4d8c);
    if (iVar9 == 0) goto LAB_1020_118c;
    uVar13 = 0x28d;
  }
  uVar16 = 0x15b;
  uVar12 = 0x10;
LAB_1020_1182:
  FUN_1058_1d72(uVar12,uVar16,uVar13,DAT_10f8_4d88);
  DAT_10f8_4ebc = 0;
  DAT_10f8_4d8c = (int *)0x0;
  DAT_10f8_01c8 = 0xffff;
  DAT_10f8_01c6 = 0xffff;
  return;
}


