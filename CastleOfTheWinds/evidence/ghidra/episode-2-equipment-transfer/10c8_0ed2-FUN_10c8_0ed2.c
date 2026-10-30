// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:0ed2; signature and types are provisional.
// Calls: [USER::DIALOGBOX, FUN_1048_0000, USER::INVALIDATERECT, FUN_1070_1b44, FUN_1070_0280, FUN_1050_1d8c, USER::SCREENTOCLIENT, FUN_1040_19de, FUN_10c8_0bb6, USER::MESSAGEBOX, FUN_1040_16b4, FUN_1050_17b0, FUN_1050_0066, FUN_10c8_0c78, USER::GETACTIVEWINDOW, FUN_1060_0808, FUN_10c8_0cec, FUN_1070_0c22, FUN_1040_1d70, USER::GETWINDOWWORD, FUN_1050_14f4, FUN_1040_10b6, FUN_10c8_1b84, FUN_1020_1000, FUN_1050_1438, FUN_1050_184a, FUN_10c8_1b54, FUN_10c8_0a06, FUN_1058_2c3c, FUN_1050_06d2, USER::SHOWCURSOR, FUN_1048_4fd4, USER::RELEASECAPTURE, FUN_1040_1768, KERNEL::MAKEPROCINSTANCE, FUN_10c8_087c, FUN_1050_0614, FUN_10c8_0cae, FUN_10d0_08d4, FUN_1050_1362, FUN_10d0_049e, FUN_10d0_09b6, FUN_1070_01c6, USER::SETCURSOR, FUN_1040_0bb6, FUN_10d0_07aa, KERNEL::FREEPROCINSTANCE, FUN_1040_16e2, FUN_1040_031a, FUN_10c8_0c30, FUN_1050_196c, FUN_10c8_0b60, USER::CLIENTTOSCREEN, FUN_1058_2a6e, FUN_1050_0162, FUN_1070_1afa]
// Callers: [OBJLISTWNDPROC, INVENTORYWNDPROC]

/* WARNING: Removing unreachable block (ram,0x10c813e6) */
/* WARNING: Removing unreachable block (ram,0x10c812ed) */

void __stdcall16far FUN_10c8_0ed2(undefined2 param_1,undefined2 param_2,int param_3)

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
  int local_e;
  int *local_c;
  int local_a;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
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
  local_1a = (uint)(param_3 == DAT_10d8_4e8e);
  if (local_1a == 0) {
    uVar13 = 0x32f0;
    local_16 = GETWINDOWWORD(unaff_CS,0);
    local_e = (int)(undefined2 *)&DAT_10d8_4c66 + local_16 * 0x11;
    local_14 = (int *)*(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + local_16 * 0x11);
  }
  else {
    local_16 = -1;
    local_e = 0;
    local_14 = DAT_10d8_4ef0;
    uVar13 = unaff_CS;
  }
  DAT_10d8_0098 = 0;
  uVar12 = uVar13;
  if (DAT_10d8_423c == 0) {
    uVar12 = 0x32f0;
    SHOWCURSOR(uVar13,0);
  }
  RELEASECAPTURE(uVar12);
  SETCURSOR(0x32f0,DAT_10d8_3d82);
  local_2e = param_1;
  local_2c = param_2;
  local_2a = param_1;
  local_28 = param_2;
  CLIENTTOSCREEN(0x32f0,&local_2e,unaff_SS);
  CLIENTTOSCREEN(0x32f0,&local_2a,unaff_SS);
  uVar13 = 0x32f0;
  SCREENTOCLIENT(0x32f0,&local_2e,unaff_SS);
  local_18 = FUN_10c8_0b60(local_2e,local_2c);
  if (((local_18 == -1) && (iVar9 = FUN_10c8_0c30(local_2e,local_2c), iVar9 != -1)) &&
     (piVar11 = (int *)*(undefined2 *)(*DAT_10d8_4ef0 + iVar9 * 5 + 0x2b), piVar11 != (int *)0x0)) {
    pcVar3 = (char *)*DAT_10d8_4e92;
    local_c = piVar11;
    if (((((*(byte *)(*piVar11 + 9) & 0x80) == 0) || (DAT_10d8_4e92 == piVar11)) ||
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
    DAT_10d8_0782 = 0xffff;
    DAT_10d8_0784 = 0xffff;
    DAT_10d8_4e92 = (int *)0x0;
    DAT_10d8_4fd4 = 0;
    return;
  }
  if (iVar9 == -1) {
    iVar9 = local_18 * 0x11;
    piVar10 = (int *)((int)(undefined2 *)&DAT_10d8_4c66 + iVar9);
    local_1c = *piVar10;
    piVar11 = (int *)*(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar9);
    if (((piVar11 == (int *)0x0) && (DAT_10d8_04d2 != 5)) && (DAT_10d8_04d2 != 0xb)) {
      uVar13 = 0x10d0;
      piVar11 = (int *)FUN_10d0_07aa(DAT_10d8_4e23,DAT_10d8_4e22);
      *(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar9) = piVar11;
      if (piVar11 == (int *)0x0) {
        DAT_10d8_0782 = 0xffff;
        DAT_10d8_0784 = 0xffff;
        DAT_10d8_4e92 = (int *)0x0;
        DAT_10d8_4fd4 = 0;
        return;
      }
    }
    uVar12 = 0x32f0;
    SCREENTOCLIENT(uVar13,&local_2a,unaff_SS);
    local_a = FUN_10c8_0bb6(local_2a,local_28,local_1c);
    if ((local_18 == local_16) && (local_a == DAT_10d8_0784)) {
      DAT_10d8_0782 = 0xffff;
      DAT_10d8_0784 = 0xffff;
      DAT_10d8_4e92 = (int *)0x0;
      DAT_10d8_4fd4 = 0;
      return;
    }
    if ((*(byte *)(*piVar11 + 9) & 0x40) == 0) {
      local_a = -1;
    }
    if (((*(char *)*piVar11 == '\x10') && (((char *)*piVar11)[1] == '\r')) &&
       (*(char *)*DAT_10d8_4e92 == '\x12')) {
      local_30 = 1;
    }
    local_26 = 100;
  }
  else {
    local_1c = DAT_10d8_4e8e;
    if (local_20 == 0) {
      local_c = DAT_10d8_4ef0;
      local_a = iVar9;
      iVar9 = FUN_1050_0614(0,iVar9,*DAT_10d8_4e92,*DAT_10d8_4ef0);
      uVar12 = 0x1050;
      if (iVar9 == 0) {
        DAT_10d8_0782 = 0xffff;
        DAT_10d8_0784 = 0xffff;
        DAT_10d8_4e92 = (int *)0x0;
        DAT_10d8_4fd4 = 0;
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
  if ((local_1a == 0) || ((*(byte *)(*DAT_10d8_4e92 + 9) & 6) != 4)) {
LAB_10c8_118a:
    if ((((*(byte *)(*DAT_10d8_4e92 + 9) & 0x80) == 0) || (piVar11 == (int *)0x0)) ||
       (iVar9 = FUN_10c8_0cec(piVar11,DAT_10d8_4e92), iVar9 == 0)) {
      local_c = piVar11;
      if ((*(byte *)(*DAT_10d8_4e92 + 9) & 8) != 0) {
        uVar13 = 0x1018;
        lVar14 = MAKEPROCINSTANCE(uVar12,DAT_10d8_3d38,0x23da);
        local_10 = (int)((ulong)lVar14 >> 0x10);
        if (lVar14 != 0) {
          DAT_10d8_3d76 = DAT_10d8_4e92;
          if ((*(char *)*local_14 == '\x10') && (*(char *)(*local_14 + 1) == '\r')) {
            DAT_10d8_3d78 = 1;
          }
          else {
            DAT_10d8_3d78 = 0;
          }
          DAT_10d8_3d7a = local_14;
          uVar16 = 0x137;
          uVar12 = 0x32f0;
          uVar13 = GETACTIVEWINDOW(0x32f0,0x137,0,DAT_10d8_3d38,uVar13);
          DAT_10d8_4e92 = (int *)DIALOGBOX(0x32f0,(int)lVar14,local_10,uVar13,uVar12,uVar16);
          FREEPROCINSTANCE(0x32f0,(int)lVar14);
        }
        if (DAT_10d8_4e92 == (int *)0x0) {
          DAT_10d8_0782 = 0xffff;
          DAT_10d8_0784 = 0xffff;
          DAT_10d8_4e92 = (int *)0x0;
          DAT_10d8_4fd4 = 0;
          return;
        }
        local_10 = DAT_10d8_3d78;
      }
      uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
      if (local_18 != local_16) {
        if (((DAT_10d8_04d2 == 5) && (local_8._2_2_ != (int *)0x0)) &&
           ((*(byte *)((int)local_8._2_2_ + 0xb) & 1) != 0)) {
          local_8 = FUN_1070_0280(((undefined1 *)*DAT_10d8_4e92)[1],*(undefined1 *)*DAT_10d8_4e92);
          FUN_1048_0000(local_74,0x24f);
          FUN_1048_4fd4(0,0x250,local_8._2_2_,(undefined2)local_8,0x26d,0x38,local_f4);
          iVar9 = DAT_10d8_4e8e;
          uVar15 = MESSAGEBOX(0x1048,0x24,local_74,unaff_SS,local_f4,unaff_SS);
          iVar8 = (int)((ulong)uVar15 >> 0x10);
          if ((int)uVar15 == 7) {
            DAT_10d8_0782 = 0xffff;
            DAT_10d8_0784 = 0xffff;
            DAT_10d8_4e92 = (int *)0x0;
            DAT_10d8_4fd4 = 0;
            return;
          }
          uVar6 = FUN_1040_16e2(iVar9);
          iVar9 = iVar8;
          uVar7 = FUN_1040_16b4();
          if (local_8 <= CONCAT22(iVar8 + iVar9 + (uint)CARRY2(uVar6,uVar7),uVar6 + uVar7)) {
            FUN_1040_1768(local_8);
            FUN_10c8_1b84();
            FUN_1050_196c(3,*DAT_10d8_4e92);
            FUN_10d0_049e();
            FUN_10d0_08d4();
            DAT_10d8_0782 = 0xffff;
            DAT_10d8_0784 = 0xffff;
            DAT_10d8_4e92 = (int *)0x0;
            DAT_10d8_4fd4 = 0;
            return;
          }
LAB_10c8_12f2:
          FUN_1048_0000(local_f4,599);
          MESSAGEBOX(0x1048,0x30,local_74,unaff_SS,local_f4,unaff_SS);
          DAT_10d8_0782 = 0xffff;
          DAT_10d8_0784 = 0xffff;
          DAT_10d8_4e92 = (int *)0x0;
          DAT_10d8_4fd4 = 0;
          return;
        }
        local_8 = CONCAT22(local_8._2_2_,(undefined2)local_8);
        uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
        local_24 = CONCAT22(local_24._2_2_,(undefined2)local_24);
        if (DAT_10d8_04d2 != -1) {
          if ((local_e == 0) || ((*(byte *)(local_e + 0xb) & 1) == 0)) {
            local_8 = CONCAT22(local_8._2_2_,(undefined2)local_8);
            uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
            local_24 = CONCAT22(local_24._2_2_,(undefined2)local_24);
            if ((local_8._2_2_ != (int *)0x0) &&
               (local_8 = CONCAT22(local_8._2_2_,(undefined2)local_8),
               uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34),
               local_24 = CONCAT22(local_24._2_2_,(undefined2)local_24),
               (*(byte *)((int)local_8._2_2_ + 0xb) & 1) != 0)) {
              pcVar3 = (char *)*DAT_10d8_4e92;
              iVar9 = FUN_1070_0c22(((undefined1 *)*DAT_10d8_4e92)[1],*(undefined1 *)*DAT_10d8_4e92)
              ;
              if (iVar9 == 0) {
                uVar13 = 0x271;
              }
              else if (((pcVar3[9] & 0x80U) == 0) ||
                      (iVar9 = FUN_1050_1d8c(DAT_10d8_4e92), iVar9 != 0)) {
                if (DAT_10d8_04d2 == 0xb) {
LAB_10c8_14fe:
                  local_8 = FUN_1058_2a6e(pcVar3);
                  FUN_1048_0000(local_74,0x270);
                  FUN_1048_4fd4(0,0x272,local_8._2_2_,(undefined2)local_8,0x26e,0x38,local_f4);
                  iVar9 = MESSAGEBOX(0x1048,0x24,local_74,unaff_SS,local_f4,unaff_SS);
                  if (iVar9 == 7) {
                    DAT_10d8_0782 = 0xffff;
                    DAT_10d8_0784 = 0xffff;
                    DAT_10d8_4e92 = (int *)0x0;
                    DAT_10d8_4fd4 = 0;
                    return;
                  }
                  local_24 = local_8;
                  if ((pcVar3[9] & 1U) == 0) {
                    if ((((*pcVar3 == '\x02') || (*pcVar3 == '\x01')) ||
                        ((*pcVar3 == '\x03' && (pcVar3[1] == '\0')))) ||
                       ((*pcVar3 == '\x04' && (pcVar3[1] == '\0')))) {
                      iVar9 = FUN_1050_196c(0,pcVar3);
                      if (iVar9 != 0) goto LAB_10c8_15cb;
                    }
                    FUN_1050_196c(3,pcVar3);
                    FUN_1060_0808(0,1,local_f4,DAT_10d8_4e92);
                    MESSAGEBOX(0x1060,0,local_74,unaff_SS,local_f4,unaff_SS);
                  }
LAB_10c8_15cb:
                  if (((((DAT_10d8_04d2 == 0xb) || (pcVar3[1] == '\0')) || ((pcVar3[9] & 6U) == 4))
                      || (*(int *)(pcVar3 + 4) == 0 && *(int *)(pcVar3 + 2) == 0)) &&
                     (local_1e = 1, DAT_10d8_04d2 != 0xb)) {
                    bVar5 = (byte)*(undefined2 *)(DAT_10d8_04d2 * 0xe + 0x432);
                    puVar1 = (uint *)(DAT_10d8_04d2 * 0xe + 0x432);
                    *puVar1 = *puVar1 ^ (byte)(bVar5 + 1 ^ bVar5) & 7;
                  }
                  if (((DAT_10d8_04d2 != 0xb) && ((pcVar3[8] & 0x20U) != 0)) &&
                     ((*(uint *)(pcVar3 + 0xe) & 0xfffc) < 0x14)) {
                    if (*pcVar3 == '\x03') {
                      uVar13 = 8;
                    }
                    else {
                      uVar13 = 3;
                    }
                    pcVar17 = pcVar3;
                    iVar9 = FUN_1040_031a(uVar13);
                    iVar9 = FUN_1058_2c3c(0,iVar9 + 2,pcVar17);
                    if (iVar9 == 0) {
                      local_1e = 1;
                    }
                  }
                  uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
                  if ((pcVar3[9] & 0x80U) != 0) {
                    FUN_10d0_09b6(DAT_10d8_4e92);
                    uVar4 = CONCAT22(local_34._2_2_,(undefined2)local_34);
                  }
                  goto LAB_10c8_13fa;
                }
                if (((pcVar3[9] & 1U) == 0) && (iVar9 = FUN_1050_196c(0,pcVar3), iVar9 == 0)) {
                  if ((*(byte *)(DAT_10d8_04d2 * 0xe + 0x432) & 7) < 4) goto LAB_10c8_14fe;
                  uVar13 = 0x3f2;
                }
                else {
                  if ((*(int *)(pcVar3 + 4) != 0 || *(int *)(pcVar3 + 2) != 0) &&
                     ((pcVar3[9] & 6U) != 4)) goto LAB_10c8_14fe;
                  uVar13 = 0x277;
                }
              }
              else {
                uVar13 = 0x371;
              }
              uVar16 = 0x270;
              uVar12 = 0x30;
              goto LAB_10c8_1181;
            }
          }
          else {
            local_8 = FUN_1070_1b44(*(undefined2 *)(*DAT_10d8_4e92 + 2),
                                    *(undefined2 *)(*DAT_10d8_4e92 + 4));
            FUN_1048_0000(local_74,0x26f);
            FUN_1048_4fd4(0,0x272,local_8._2_2_,(undefined2)local_8,0x26d,0x38,local_f4);
            iVar9 = DAT_10d8_4e8e;
            uVar15 = MESSAGEBOX(0x1048,0x24,local_74,unaff_SS,local_f4,unaff_SS);
            iVar8 = (int)((ulong)uVar15 >> 0x10);
            if ((int)uVar15 == 7) {
              DAT_10d8_0782 = 0xffff;
              DAT_10d8_0784 = 0xffff;
              DAT_10d8_4e92 = (int *)0x0;
              DAT_10d8_4fd4 = 0;
              return;
            }
            uVar6 = FUN_1040_16e2(iVar9);
            iVar9 = iVar8;
            uVar7 = FUN_1040_16b4();
            uVar4 = local_8;
            if (CONCAT22(iVar8 + iVar9 + (uint)CARRY2(uVar6,uVar7),uVar6 + uVar7) < local_8)
            goto LAB_10c8_12f2;
          }
        }
      }
LAB_10c8_13fa:
      local_34 = uVar4;
      if (local_10 != 0) {
        FUN_1050_06d2(DAT_10d8_0782,local_14,DAT_10d8_4e92);
      }
      if (local_30 == 0) {
        if (local_1e == 0) {
          iVar9 = FUN_1050_0162(local_14 != local_c,local_a,local_c,DAT_10d8_4e92);
          if (iVar9 == 0) goto LAB_10c8_16a2;
        }
        if (local_34 != 0) {
          FUN_1040_1768(local_34);
          FUN_1050_196c(2,*DAT_10d8_4e92);
        }
        if (local_24 != 0) {
          FUN_1040_19de(local_24);
        }
        if ((((local_1a == 0) && ((*(byte *)(local_e + 0xb) & 1) != 0)) && (DAT_10d8_04d2 == -1)) &&
           (*(int *)(*local_14 + 0x24) == 0)) {
          iVar9 = ((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3;
          local_8._2_2_ = (int *)(uint)*(byte *)(iVar9 + 0xcf4);
          iVar8 = FUN_1070_1afa(*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[(int)local_8._2_2_]);
          if (iVar8 != 0) {
            FUN_1070_01c6(local_8._2_2_);
            *(undefined1 *)(iVar9 + 0xcf4) = 0;
            *(undefined2 *)(local_e + 0xf) = 0;
          }
        }
        if (local_1a != 0) {
          FUN_1050_1438(DAT_10d8_0782,DAT_10d8_4e92);
        }
        if (DAT_10d8_4ef0 == local_c) {
          FUN_1050_1362(local_a,DAT_10d8_4e92);
        }
      }
      else {
        if (*(char *)*DAT_10d8_4e92 == '\x12') {
          iVar9 = FUN_1050_17b0(local_c,DAT_10d8_4e92);
          if (iVar9 != 0) {
            FUN_1050_0066(DAT_10d8_4e92);
            DAT_10d8_4e92 = (int *)0x0;
            goto LAB_10c8_179d;
          }
        }
        else {
          FUN_1050_184a(local_c,DAT_10d8_4e92);
        }
LAB_10c8_16a2:
        iVar9 = DAT_10d8_0782;
        if ((local_1a == 0) && (iVar9 = DAT_10d8_0784, (*(byte *)(*local_14 + 9) & 0x40) == 0)) {
          iVar9 = -1;
        }
        FUN_1050_0162(0,iVar9,local_14,DAT_10d8_4e92);
      }
LAB_10c8_179d:
      uVar13 = 0x10d0;
      FUN_10d0_049e();
      if ((*(char *)*DAT_10d8_4e92 == '\x10') && (*(char *)(*DAT_10d8_4e92 + 1) == '\r')) {
        iVar9 = FUN_10c8_0cae(DAT_10d8_4e92);
        if (iVar9 != -1) {
          uVar13 = 0x32f0;
          INVALIDATERECT(0x10d0,0,0,0,
                         *(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c66 + iVar9 * 0x11));
        }
      }
      iVar8 = local_a;
      iVar9 = local_18;
      uVar12 = uVar13;
      if (local_20 == 0) {
        if (DAT_10d8_4e8e == local_1c) {
          DAT_10d8_425c = local_a;
          FUN_10c8_087c(0xffff);
          FUN_10c8_0c78(iVar8);
        }
        else {
          FUN_10c8_087c(local_18);
          uVar12 = 0x32f0;
          INVALIDATERECT(uVar13,1,0,0,local_1c);
          FUN_10c8_0a06(0,local_1c);
          piVar11 = (int *)(iVar9 * 0x11 + 0x4c73);
          if (*piVar11 == -1) {
            *piVar11 = 0;
          }
        }
      }
      else {
        iVar9 = FUN_10c8_0cae(local_c);
        if (iVar9 != -1) {
          INVALIDATERECT(uVar13,0,0,0,
                         *(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c66 + iVar9 * 0x11));
          uVar12 = 0x32f0;
        }
      }
      if (local_1a == 0) {
        INVALIDATERECT(uVar12,1,0,0,param_3);
        FUN_10c8_0a06(0,param_3);
        if ((*(int *)(local_e + 0xf) == 0) || (*(int *)(*local_14 + 0x24) == 0)) {
          *(undefined2 *)(local_16 * 0x11 + 0x4c73) = 0xffff;
        }
        else {
          piVar11 = (int *)(local_16 * 0x11 + 0x4c73);
          if (*(int *)(*local_14 + 0x24) <= *piVar11) {
            piVar2 = piVar11;
            *piVar2 = *piVar2 + -1;
          }
        }
        DAT_10d8_0784 = -1;
      }
      else {
        FUN_10c8_0c78(DAT_10d8_0782);
      }
      FUN_10c8_1b54();
      if (DAT_10d8_4e92 != (int *)0x0) {
        if (local_1e != 0) {
          FUN_1050_0066(DAT_10d8_4e92);
        }
        DAT_10d8_4e92 = (int *)0x0;
      }
      DAT_10d8_4fd4 = 0;
      DAT_10d8_0782 = 0xffff;
      uVar13 = FUN_1040_10b6(local_26,0);
      FUN_1040_0bb6(0,uVar13);
      iVar9 = FUN_1020_1000();
      if (iVar9 != 0) {
        FUN_1040_1d70(0x30,0x15b,0x3f8,DAT_10d8_4e8e);
        return;
      }
      return;
    }
    uVar13 = 0x2e4;
  }
  else {
    uVar12 = 0x1050;
    iVar9 = FUN_1050_14f4(DAT_10d8_0782,DAT_10d8_4e92);
    if (iVar9 == 0) goto LAB_10c8_118a;
    uVar13 = 0x28d;
  }
  uVar16 = 0x15b;
  uVar12 = 0x10;
LAB_10c8_1181:
  FUN_1040_1d70(uVar12,uVar16,uVar13,DAT_10d8_4e8e);
  DAT_10d8_4fd4 = 0;
  DAT_10d8_4e92 = (int *)0x0;
  DAT_10d8_0784 = 0xffff;
  DAT_10d8_0782 = 0xffff;
  return;
}


