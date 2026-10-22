// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10d0:0eda; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, USER::GETDC, FUN_1048_54a8, GDI::SELECTOBJECT, FUN_10d0_0a10, GDI::GETTEXTEXTENT, FUN_1070_1b44, FUN_1058_2a6e, FUN_1050_196c, FUN_1060_0808, FUN_1060_0000, FUN_1048_4fd4, USER::RELEASEDC, FUN_1070_0c22, FUN_1048_0000, KERNEL::LOCALUNLOCK]
// Callers: [OBJLISTWNDPROC, INVENTORYWNDPROC]

undefined4 __stdcall16far FUN_10d0_0eda(uint param_1,undefined2 param_2)

{
  char *pcVar1;
  byte bVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  uint uVar6;
  int unaff_BP;
  int *piVar7;
  int *piVar8;
  char *pcVar9;
  char *pcVar10;
  undefined2 uVar11;
  undefined2 uVar12;
  undefined2 unaff_SS;
  undefined4 uVar13;
  char *pcVar14;
  char acStack_11f [257];
  undefined2 local_1e;
  undefined2 local_1c;
  undefined2 local_1a;
  undefined2 local_18;
  int local_16;
  char *local_14;
  int local_12;
  int local_10;
  uint local_e;
  char *local_c;
  int *local_a;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_10 = 0;
  local_e = 0;
  local_a = (int *)&DAT_10d8_4d30;
  uVar11 = param_2;
  local_c = (char *)LOCALLOCK();
  local_12 = GETDC(0x32f0,DAT_10d8_4a5e,uVar11);
  if (local_12 == 0) {
    LOCALUNLOCK(0x32f0,param_2);
    local_e = 0;
    local_10 = 0;
    goto LAB_10d0_1407;
  }
  local_16 = SELECTOBJECT(0x32f0,DAT_10d8_3d94);
  uVar11 = 0x1060;
  FUN_1060_0808(0,1,acStack_11f + 1,param_2);
  if (*(int *)(local_c + 6) != 0) {
    pcVar10 = acStack_11f;
    uVar4 = 0xffff;
    do {
      pcVar10 = pcVar10 + 1;
      if (uVar4 == 0) break;
      uVar4 = uVar4 - 1;
    } while (*pcVar10 != '\0');
    uVar11 = 0x1048;
    FUN_1048_0000(acStack_11f + ~uVar4,0x315);
    pcVar9 = (char *)**(undefined2 **)(local_c + 6);
    pcVar10 = acStack_11f + 1;
    uVar4 = 0xffff;
    do {
      if (uVar4 == 0) break;
      uVar4 = uVar4 - 1;
      pcVar14 = pcVar9;
      pcVar9 = pcVar9 + 1;
    } while (*pcVar14 != '\0');
    uVar4 = ~uVar4;
    pcVar9 = pcVar9 + -uVar4;
    iVar5 = -1;
    do {
      if (iVar5 == 0) break;
      iVar5 = iVar5 + -1;
      pcVar14 = pcVar10;
      pcVar10 = pcVar10 + 1;
    } while (*pcVar14 != '\0');
    pcVar10 = pcVar10 + -1;
    for (uVar6 = uVar4 >> 1; uVar6 != 0; uVar6 = uVar6 - 1) {
      pcVar1 = pcVar10;
      pcVar10 = pcVar10 + 2;
      pcVar14 = pcVar9;
      pcVar9 = pcVar9 + 2;
      *(undefined2 *)pcVar1 = *(undefined2 *)pcVar14;
    }
    for (uVar4 = (uint)((uVar4 & 1) != 0); uVar4 != 0; uVar4 = uVar4 - 1) {
      pcVar1 = pcVar10;
      pcVar10 = pcVar10 + 1;
      pcVar14 = pcVar9;
      pcVar9 = pcVar9 + 1;
      *pcVar1 = *pcVar14;
    }
  }
  pcVar10 = acStack_11f;
  uVar4 = 0xffff;
  do {
    pcVar10 = pcVar10 + 1;
    if (uVar4 == 0) break;
    uVar4 = uVar4 - 1;
  } while (*pcVar10 != '\0');
  uVar13 = GETTEXTEXTENT(uVar11,~uVar4 - 1,acStack_11f + 1,unaff_SS);
  local_10 = (int)((ulong)uVar13 >> 0x10);
  local_e = (uint)uVar13;
  uVar11 = 0x1048;
  DAT_10d8_4d32 = local_10;
  DAT_10d8_4d30 = FUN_1048_54a8(acStack_11f + 1);
  pcVar14 = (char *)CONCAT22(local_8._2_2_,(char *)local_8);
  if (DAT_10d8_4d30 != 0) {
    piVar7 = (int *)&DAT_10d8_4d34;
    if ((param_1 & 3) != 0) {
      iVar5 = 0;
      if ((param_1 & 1) == 0) {
        if ((param_1 & 2) != 0) {
          iVar3 = FUN_1070_0c22(local_c[1],*local_c);
          pcVar14 = (char *)CONCAT22(local_8._2_2_,(char *)local_8);
          if (iVar3 != 0) {
            if (((local_c[9] & 1U) != 0) || (iVar3 = FUN_1050_196c(0,local_c), iVar3 != 0)) {
              if ((DAT_10d8_04d2 != 0xb) &&
                 ((pcVar14 = (char *)CONCAT22(local_8._2_2_,(char *)local_8),
                  *(int *)(local_c + 4) == 0 && *(int *)(local_c + 2) == 0 ||
                  (pcVar14 = (char *)CONCAT22(local_8._2_2_,(char *)local_8), (local_c[9] & 6U) == 4
                  )))) goto LAB_10d0_1052;
            }
            iVar5 = 0x61;
            pcVar14 = (char *)FUN_1058_2a6e(local_c);
          }
        }
      }
      else {
        iVar5 = 0x60;
        pcVar14 = (char *)FUN_1070_1b44(*(undefined2 *)(local_c + 2),*(undefined2 *)(local_c + 4));
      }
LAB_10d0_1052:
      local_8._2_2_ = (int)((ulong)pcVar14 >> 0x10);
      local_8._0_2_ = (char *)pcVar14;
      if (iVar5 != 0) {
        FUN_1048_4fd4(0,0,0,local_8._2_2_,(char *)local_8,iVar5,acStack_11f + 1);
        local_8 = pcVar14;
        pcVar10 = acStack_11f;
        uVar4 = 0xffff;
        do {
          pcVar10 = pcVar10 + 1;
          if (uVar4 == 0) break;
          uVar4 = uVar4 - 1;
        } while (*pcVar10 != '\0');
        uVar13 = GETTEXTEXTENT(0x1048,~uVar4 - 1,acStack_11f + 1,unaff_SS);
        DAT_10d8_4d36 = (int)((ulong)uVar13 >> 0x10);
        local_e = ((uint)uVar13 - local_e & ~-(uint)((uint)uVar13 < local_e)) + local_e;
        local_10 = local_10 + DAT_10d8_4d36;
        uVar11 = 0x1048;
        DAT_10d8_4d34 = FUN_1048_54a8(acStack_11f + 1);
        pcVar14 = local_8;
        if (DAT_10d8_4d34 == 0) goto LAB_10d0_13cd;
        piVar7 = (int *)&DAT_10d8_4d38;
      }
    }
    local_8 = pcVar14;
    FUN_1060_0000(&local_1e,&local_1a,param_2);
    FUN_1048_4fd4(0,local_1c,local_1e,local_18,local_1a,0x4b,acStack_11f + 1);
    pcVar10 = acStack_11f;
    uVar4 = 0xffff;
    do {
      pcVar10 = pcVar10 + 1;
      if (uVar4 == 0) break;
      uVar4 = uVar4 - 1;
    } while (*pcVar10 != '\0');
    uVar13 = GETTEXTEXTENT(0x1048,~uVar4 - 1,acStack_11f + 1,unaff_SS);
    iVar5 = (int)((ulong)uVar13 >> 0x10);
    piVar7[1] = iVar5;
    local_e = ((uint)uVar13 - local_e & ~-(uint)((uint)uVar13 < local_e)) + local_e;
    local_10 = local_10 + iVar5;
    uVar11 = 0x1048;
    iVar5 = FUN_1048_54a8(acStack_11f + 1);
    pcVar10 = local_c;
    *piVar7 = iVar5;
    pcVar14 = local_8;
    if (iVar5 != 0) {
      piVar8 = piVar7 + 2;
      if ((local_c[9] & 0x80U) == 0) {
        local_a = piVar8;
        if ((local_c[9] & 1U) == 0) {
          uVar11 = 0x1050;
          iVar5 = FUN_1050_196c(0,local_c);
          pcVar14 = local_8;
          if (iVar5 == 0) goto LAB_10d0_13cd;
        }
        pcVar9 = pcVar10 + 0xc;
        bVar2 = pcVar10[10];
        local_8._2_2_ = 0;
        pcVar10 = (char *)(bVar2 & 0xf);
        pcVar14 = (char *)ZEXT24((char *)local_8);
        if ((bVar2 & 0xf) != 0) {
          do {
            local_14 = pcVar10;
            FUN_10d0_0a10(acStack_11f + 1,pcVar9,local_c);
            if (acStack_11f[1] != '\0') {
              pcVar10 = acStack_11f;
              uVar4 = 0xffff;
              do {
                pcVar10 = pcVar10 + 1;
                if (uVar4 == 0) break;
                uVar4 = uVar4 - 1;
              } while (*pcVar10 != '\0');
              uVar13 = GETTEXTEXTENT(uVar11,~uVar4 - 1,acStack_11f + 1,unaff_SS);
              piVar7 = local_a;
              iVar5 = (int)((ulong)uVar13 >> 0x10);
              local_a[1] = iVar5;
              local_e = ((uint)uVar13 - local_e & ~-(uint)((uint)uVar13 < local_e)) + local_e;
              local_10 = local_10 + iVar5;
              uVar11 = 0x1048;
              iVar5 = FUN_1048_54a8(acStack_11f + 1);
              *piVar7 = iVar5;
              pcVar14 = (char *)CONCAT22(local_8._2_2_,(char *)local_8);
              if (iVar5 == 0) break;
              local_a = local_a + 2;
              if ((pcVar9[1] & 0x80U) != 0) {
                pcVar9 = pcVar9 + 10;
                local_8._2_2_ = local_8._2_2_ + 1;
              }
            }
            pcVar9 = pcVar9 + 10;
            local_8._2_2_ = local_8._2_2_ + 1;
            pcVar10 = local_14;
            pcVar14 = (char *)CONCAT22(local_8._2_2_,(char *)local_8);
          } while (local_8._2_2_ < (int)local_14);
        }
      }
      else {
        local_14 = local_c;
        FUN_1048_4fd4(0,*(undefined2 *)(local_c + 0x1a),*(undefined2 *)(local_c + 0x18),
                      *(undefined2 *)(local_c + 0x16),*(undefined2 *)(local_c + 0x14),0x58,
                      acStack_11f + 1);
        pcVar10 = acStack_11f;
        uVar4 = 0xffff;
        do {
          pcVar10 = pcVar10 + 1;
          if (uVar4 == 0) break;
          uVar4 = uVar4 - 1;
        } while (*pcVar10 != '\0');
        uVar13 = GETTEXTEXTENT(0x1048,~uVar4 - 1,acStack_11f + 1,unaff_SS);
        iVar5 = (int)((ulong)uVar13 >> 0x10);
        piVar7[3] = iVar5;
        local_e = ((uint)uVar13 - local_e & ~-(uint)((uint)uVar13 < local_e)) + local_e;
        local_10 = local_10 + iVar5;
        uVar11 = 0x1048;
        iVar5 = FUN_1048_54a8(acStack_11f + 1);
        *piVar8 = iVar5;
        pcVar14 = local_8;
        if (iVar5 != 0) {
          piVar8 = piVar7 + 4;
          if ((local_14[9] & 0x10U) != 0) {
            FUN_1048_4fd4(0,0,0,*(undefined2 *)(local_14 + 0x1e),*(undefined2 *)(local_14 + 0x1c),
                          0x59,acStack_11f + 1);
            pcVar10 = acStack_11f;
            uVar4 = 0xffff;
            do {
              pcVar10 = pcVar10 + 1;
              if (uVar4 == 0) break;
              uVar4 = uVar4 - 1;
            } while (*pcVar10 != '\0');
            uVar13 = GETTEXTEXTENT(0x1048,~uVar4 - 1,acStack_11f + 1,unaff_SS);
            iVar5 = (int)((ulong)uVar13 >> 0x10);
            piVar7[5] = iVar5;
            local_e = ((uint)uVar13 - local_e & ~-(uint)((uint)uVar13 < local_e)) + local_e;
            local_10 = local_10 + iVar5;
            uVar11 = 0x1048;
            iVar5 = FUN_1048_54a8(acStack_11f + 1);
            *piVar8 = iVar5;
            pcVar14 = local_8;
            if (iVar5 == 0) goto LAB_10d0_13cd;
            piVar8 = piVar7 + 6;
          }
          if ((local_14[9] & 0x20U) != 0) {
            FUN_1048_4fd4(0,0,0,*(undefined2 *)(local_14 + 0x22),*(undefined2 *)(local_14 + 0x20),
                          0x5a,acStack_11f + 1);
            pcVar10 = acStack_11f;
            uVar4 = 0xffff;
            do {
              pcVar10 = pcVar10 + 1;
              if (uVar4 == 0) break;
              uVar4 = uVar4 - 1;
            } while (*pcVar10 != '\0');
            uVar13 = GETTEXTEXTENT(0x1048,~uVar4 - 1,acStack_11f + 1,unaff_SS);
            iVar5 = (int)((ulong)uVar13 >> 0x10);
            piVar8[1] = iVar5;
            local_e = ((uint)uVar13 - local_e & ~-(uint)((uint)uVar13 < local_e)) + local_e;
            local_10 = local_10 + iVar5;
            uVar11 = 0x1048;
            iVar5 = FUN_1048_54a8(acStack_11f + 1);
            *piVar8 = iVar5;
            pcVar14 = local_8;
            if (iVar5 == 0) goto LAB_10d0_13cd;
            piVar8 = piVar8 + 2;
          }
          uVar11 = 0x1048;
          pcVar14 = local_8;
          if ((*local_14 == '\x10') && (local_14[1] == '\r')) {
            local_8._2_2_ = 0;
            local_8._0_2_ = local_14 + 0x2b;
            do {
              FUN_1060_0808(0,1,acStack_11f + 1,*(undefined2 *)(char *)local_8);
              pcVar10 = acStack_11f;
              uVar4 = 0xffff;
              do {
                pcVar10 = pcVar10 + 1;
                if (uVar4 == 0) break;
                uVar4 = uVar4 - 1;
              } while (*pcVar10 != '\0');
              uVar13 = GETTEXTEXTENT(0x1060,~uVar4 - 1,acStack_11f + 1,unaff_SS);
              iVar5 = (int)((ulong)uVar13 >> 0x10);
              piVar8[1] = iVar5;
              local_e = ((uint)uVar13 - local_e & ~-(uint)((uint)uVar13 < local_e)) + local_e;
              local_10 = local_10 + iVar5;
              uVar11 = 0x1048;
              iVar5 = FUN_1048_54a8(acStack_11f + 1);
              *piVar8 = iVar5;
              pcVar14 = (char *)CONCAT22(local_8._2_2_,(char *)local_8);
              if (iVar5 == 0) break;
              piVar8 = piVar8 + 2;
              local_8._0_2_ = (char *)local_8 + 5;
              local_8._2_2_ = local_8._2_2_ + 1;
              pcVar14 = (char *)CONCAT22(local_8._2_2_,(char *)local_8);
            } while (local_8._2_2_ < 4);
          }
        }
      }
    }
  }
LAB_10d0_13cd:
  uVar12 = uVar11;
  local_8 = pcVar14;
  if (local_16 != 0) {
    uVar12 = 0x32f0;
    SELECTOBJECT(uVar11,local_16);
  }
  uVar11 = DAT_10d8_4a5e;
  RELEASEDC(uVar12,local_12);
  LOCALUNLOCK(0x32f0,param_2,uVar11);
LAB_10d0_1407:
  return CONCAT22(local_10,local_e);
}


