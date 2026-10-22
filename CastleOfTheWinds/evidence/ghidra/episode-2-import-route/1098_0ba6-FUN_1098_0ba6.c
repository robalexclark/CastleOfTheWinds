// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:0ba6; signature and types are provisional.
// Calls: [FUN_1090_1e5c, USER::SETSCROLLPOS, KERNEL::GLOBALUNLOCK, FUN_1098_1d1e, FUN_1010_0724, FUN_1070_1bbe, FUN_1040_1faa, FUN_1010_0522, FUN_1010_01fa, FUN_1038_0000, FUN_1098_1ca0, FUN_1028_0464, FUN_1010_01e0, FUN_1040_072a, FUN_1048_0000, USER::LOADICON, FUN_1000_1b60, KERNEL::GLOBALLOCK, FUN_1018_0e2c, FUN_1098_2df2, FUN_1008_0d4c, FUN_1038_09d0, KERNEL::LSTRCPY, FUN_1040_1afe, FUN_1098_1ffc, FUN_1008_351a, COMMDLG::GETOPENFILENAME, USER::SHOWCURSOR, FUN_1098_2876, KERNEL::GLOBALFREE, FUN_1098_1a1c, FUN_1010_0932, USER::SETSCROLLRANGE, FUN_1000_1e7a, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, USER::INVALIDATERECT, KERNEL::GLOBALALLOC, FUN_1098_2d26, FUN_1040_1d70, FUN_1038_07d4, USER::SETCURSOR, USER::MESSAGEBOX, FUN_1088_21aa, FUN_1040_1f56, FUN_10d0_049e, FUN_1008_35c6, FUN_1098_225a, FUN_1010_00bc]
// Callers: [WNDPROC]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

void __cdecl16far FUN_1098_0ba6(void)

{
  uint *puVar1;
  char *pcVar2;
  undefined1 *puVar3;
  char *pcVar4;
  uint *puVar5;
  undefined2 *puVar6;
  int iVar7;
  int iVar8;
  uint uVar9;
  uint uVar10;
  int iVar11;
  uint extraout_DX;
  uint extraout_DX_00;
  uint extraout_DX_01;
  uint *puVar12;
  uint *puVar13;
  int unaff_BP;
  int *piVar14;
  char *pcVar15;
  char *pcVar16;
  undefined2 *puVar17;
  undefined1 *puVar18;
  uint *puVar19;
  undefined2 uVar20;
  undefined2 unaff_SS;
  undefined4 uVar21;
  long lVar22;
  undefined2 *puVar23;
  int iVar24;
  undefined1 local_3c8 [198];
  int local_302;
  char local_300;
  char local_2ff;
  undefined2 local_2fa;
  undefined2 local_2f8;
  undefined2 local_2f6;
  undefined2 local_2f4;
  undefined2 local_2f2;
  undefined2 local_2f0;
  undefined2 local_2ee;
  undefined2 local_2ec;
  undefined2 local_2ea;
  undefined2 local_2e8;
  undefined2 local_2e6;
  undefined2 local_2e4;
  undefined2 local_2e2;
  undefined2 local_2e0;
  uint local_282 [56];
  uint local_212 [2];
  undefined1 local_20e [158];
  char local_170 [82];
  char local_11e [80];
  undefined2 local_ce;
  undefined2 local_cc;
  undefined2 local_ca;
  undefined2 local_c6;
  undefined2 local_c4;
  undefined2 local_ba;
  undefined2 local_b8;
  char *local_b6;
  undefined2 local_86 [2];
  undefined2 local_82;
  undefined2 uStack_80;
  undefined2 uStack_7e;
  undefined1 uStack_7c;
  undefined2 local_7b;
  undefined2 local_79;
  undefined2 local_77;
  undefined2 local_75;
  undefined2 local_73;
  undefined2 local_71;
  undefined2 local_6f;
  undefined2 local_6d;
  undefined2 local_6b;
  int local_69;
  int local_67;
  undefined2 local_65;
  uint local_46;
  uint local_44;
  uint local_38;
  uint local_36;
  uint local_2a;
  uint local_28;
  uint local_1c;
  undefined2 local_1a;
  undefined2 local_18;
  undefined4 local_16;
  int *local_12;
  int local_10;
  uint *local_e;
  undefined2 *local_c;
  int local_a;
  undefined2 *local_8;
  uint *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_8 = (undefined2 *)FUN_1040_1f56(0x30,0x42);
  if (local_8 != (undefined2 *)0x0) {
    local_6 = (uint *)LOCALLOCK(0x1040,local_8);
    LSTRCPY(0x32f0,0x1e5,0x32f0,local_6);
    uVar9 = 0xffff;
    puVar12 = local_6;
    do {
      if (uVar9 == 0) break;
      uVar9 = uVar9 - 1;
      pcVar2 = (char *)puVar12;
      puVar12 = (uint *)((int)puVar12 + 1);
    } while (*pcVar2 != '\0');
    local_6 = (uint *)((int)local_6 + ~uVar9);
    iVar24 = 0x10d8;
    LSTRCPY(0x32f0,0x1df,0x32f0,local_6);
    uVar9 = 0xffff;
    puVar12 = local_6;
    do {
      if (uVar9 == 0) break;
      uVar9 = uVar9 - 1;
      pcVar2 = (char *)puVar12;
      puVar12 = (uint *)((int)puVar12 + 1);
    } while (*pcVar2 != '\0');
    local_6 = (uint *)((int)local_6 + ~uVar9);
    *(char *)local_6 = '\0';
    pcVar15 = (char *)&DAT_10d8_49c8;
    pcVar16 = local_11e;
    uVar9 = 0xffff;
    do {
      if (uVar9 == 0) break;
      uVar9 = uVar9 - 1;
      pcVar2 = pcVar15;
      pcVar15 = pcVar15 + 1;
    } while (*pcVar2 != '\0');
    uVar9 = ~uVar9;
    pcVar15 = pcVar15 + -uVar9;
    for (uVar10 = uVar9 >> 1; uVar10 != 0; uVar10 = uVar10 - 1) {
      pcVar4 = pcVar16;
      pcVar16 = pcVar16 + 2;
      pcVar2 = pcVar15;
      pcVar15 = pcVar15 + 2;
      *(undefined2 *)pcVar4 = *(undefined2 *)pcVar2;
    }
    for (uVar9 = (uint)((uVar9 & 1) != 0); uVar9 != 0; uVar9 = uVar9 - 1) {
      pcVar4 = pcVar16;
      pcVar16 = pcVar16 + 1;
      pcVar2 = pcVar15;
      pcVar15 = pcVar15 + 1;
      *pcVar4 = *pcVar2;
    }
    if (DAT_10d8_49c8 == '\0') {
      local_170[2] = 0;
    }
    else {
      pcVar16 = (char *)&DAT_10d8_49c8;
      pcVar15 = local_170;
      uVar9 = 0xffff;
      do {
        if (uVar9 == 0) break;
        uVar9 = uVar9 - 1;
        pcVar2 = pcVar16;
        pcVar16 = pcVar16 + 1;
      } while (*pcVar2 != '\0');
      uVar9 = ~uVar9;
      pcVar16 = pcVar16 + -uVar9;
      for (uVar10 = uVar9 >> 1; pcVar15 = pcVar15 + 2, uVar10 != 0; uVar10 = uVar10 - 1) {
        pcVar2 = pcVar16;
        pcVar16 = pcVar16 + 2;
        *(undefined2 *)pcVar15 = *(undefined2 *)pcVar2;
      }
      for (uVar9 = (uint)((uVar9 & 1) != 0); uVar9 != 0; uVar9 = uVar9 - 1) {
        pcVar4 = pcVar15;
        pcVar15 = pcVar15 + 1;
        pcVar2 = pcVar16;
        pcVar16 = pcVar16 + 1;
        *pcVar4 = *pcVar2;
      }
      pcVar16 = local_170 + 2;
      uVar9 = 0xffff;
      do {
        if (uVar9 == 0) break;
        uVar9 = uVar9 - 1;
        pcVar2 = pcVar16;
        pcVar16 = pcVar16 + 1;
      } while (*pcVar2 != '\0');
      for (pcVar16 = local_170 + ~uVar9; (local_170 + 2 < pcVar16 && (*pcVar16 != '\\'));
          pcVar16 = pcVar16 + -1) {
      }
      *pcVar16 = '\0';
      if (local_170 + 2 < pcVar16) {
        pcVar16 = pcVar16 + 1;
        pcVar15 = local_11e;
        uVar9 = 0xffff;
        do {
          if (uVar9 == 0) break;
          uVar9 = uVar9 - 1;
          pcVar2 = pcVar16;
          pcVar16 = pcVar16 + 1;
        } while (*pcVar2 != '\0');
        uVar9 = ~uVar9;
        pcVar16 = pcVar16 + -uVar9;
        for (uVar10 = uVar9 >> 1; uVar10 != 0; uVar10 = uVar10 - 1) {
          pcVar4 = pcVar15;
          pcVar15 = pcVar15 + 2;
          pcVar2 = pcVar16;
          pcVar16 = pcVar16 + 2;
          *(undefined2 *)pcVar4 = *(undefined2 *)pcVar2;
        }
        for (uVar9 = (uint)((uVar9 & 1) != 0); uVar9 != 0; uVar9 = uVar9 - 1) {
          pcVar4 = pcVar15;
          pcVar15 = pcVar15 + 1;
          pcVar2 = pcVar16;
          pcVar16 = pcVar16 + 1;
          *pcVar4 = *pcVar2;
        }
      }
    }
    puVar6 = local_8;
    puVar17 = &local_ce;
    for (iVar11 = 0x48; iVar11 != 0; iVar11 = iVar11 + -1) {
      puVar23 = puVar17;
      puVar17 = (undefined2 *)((int)puVar17 + 1);
      *(undefined1 *)puVar23 = 0;
    }
    local_ce = 0x48;
    local_cc = 0;
    local_ca = DAT_10d8_4dc6;
    local_c6 = *puVar6;
    local_c4 = 0x10d8;
    local_ba = 1;
    local_b8 = 0;
    local_b6 = local_11e;
    FUN_1048_0000(local_20e,0x400);
    iVar11 = GETOPENFILENAME(0x1048,&local_ce);
    if (iVar11 == 0) {
      if (puVar6 == (undefined2 *)0x0) {
        return;
      }
      LOCALUNLOCK(0x32f0,puVar6);
      FUN_1040_1faa(puVar6);
      return;
    }
    if (puVar6 != (undefined2 *)0x0) {
      LOCALUNLOCK(0x32f0,puVar6);
      FUN_1040_1faa(puVar6);
    }
    local_10 = FUN_1010_01e0(local_11e,0x760);
    if (local_10 != 0) {
      if (DAT_10d8_4fce == '\x01') {
        DAT_10d8_4e94._0_1_ = 0;
        FUN_1000_1e7a(4);
        FUN_1008_35c6();
      }
      FUN_1010_0724(local_10,0,0,0x1000);
      SHOWCURSOR(0x1010,1);
      SETCURSOR(0x32f0,DAT_10d8_3d86);
      iVar11 = FUN_1010_01fa(&local_302,0x80,1,local_10);
      if ((iVar11 == 1) &&
         ((((local_302 == 0x7777 ||
            (local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16), local_302 == 0x7776)) &&
           (local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16), local_300 == '\x01')) &&
          ((local_2ff == '\x01' ||
           (local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16), local_2ff == '\0')))))) {
        local_1c = (uint)(local_302 == 0x7776);
        iVar11 = FUN_1010_0522(local_10,local_2fa,local_2f8,0);
        local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
        if (iVar11 == 0) {
          uVar20 = 0x1010;
          iVar11 = FUN_1010_01fa((undefined2 *)&DAT_10d8_4dee,0x80,1,local_10);
          local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
          if (iVar11 == 1) {
            if ((local_1c != 0) && ((DAT_10d8_4e20 & 2) == 0)) {
              FUN_1040_1d70(0,0x157,0x3e3,DAT_10d8_4fc6);
              uVar20 = 0x1010;
              FUN_1010_00bc(local_10);
              goto LAB_1098_0eb3;
            }
            if (local_1c != 0) {
              puVar18 = (undefined1 *)&DAT_10d8_4e34;
              for (iVar11 = 0x1b; iVar11 != 0; iVar11 = iVar11 + -1) {
                puVar3 = puVar18;
                puVar18 = puVar18 + 1;
                *puVar3 = 0;
              }
            }
            if (DAT_10d8_4e29 != '\0') {
              uVar20 = 0x1018;
              DAT_10d8_4e2a = FUN_1018_0e2c(local_11e,(undefined1 *)&DAT_10d8_4294);
              if (DAT_10d8_4e2a == 0) {
                DAT_10d8_4e29 = '\0';
                DAT_10d8_4294 = 0;
              }
            }
            if (DAT_10d8_4e29 == '\0') {
              DAT_10d8_4e2a = LOADICON(uVar20,0x144 - (uint)(DAT_10d8_4e28 == '\0'),0);
            }
            FUN_1008_351a();
            iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10d8_41a0,1,0x50,local_10);
            local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
            if (iVar11 == 0x50) {
              iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10d8_4a1e,2,0x20,local_10);
              local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
              if (iVar11 == 0x20) {
                iVar11 = FUN_1010_01fa(0x90,6,1,local_10);
                local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                if (iVar11 == 1) {
                  iVar11 = FUN_1010_01fa((undefined2 *)&DAT_10d8_4e76,6,4,local_10);
                  local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                  if (iVar11 == 4) {
                    iVar11 = FUN_1010_01fa(0x558,0xc,0x28,local_10);
                    local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                    if (iVar11 == 0x28) {
                      iVar11 = FUN_1010_01fa(0x73a,2,10,local_10);
                      local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                      if (iVar11 == 10) {
                        iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10d8_4294,1,0x50,local_10);
                        local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                        if (iVar11 == 0x50) {
                          DAT_10d8_4ef0 = FUN_1098_1a1c(0,local_10);
                          local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                          if (DAT_10d8_4ef0 != 0) {
                            iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10d8_41f2,3,1,local_10);
                            local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                            if (iVar11 == 1) {
                              iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10d8_3d8c,5,1,local_10);
                              local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                              if (iVar11 == 1) {
                                iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10d8_3d91,1,1,local_10);
                                local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                if (iVar11 == 1) {
                                  iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10d8_3d7c,6,1,local_10);
                                  local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                  if (iVar11 == 1) {
                                    iVar11 = FUN_1010_0522(local_10,local_2f6,local_2f4,0);
                                    local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                    if (iVar11 == 0) {
                                      iVar11 = FUN_1010_01fa(local_86,0x40,1,local_10);
                                      local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                      if (iVar11 == 1) {
                                        if (local_1c == 0) {
                                          _DAT_10d8_4fce = local_86[0];
                                          _DAT_10d8_4d58 = local_82;
                                          _DAT_10d8_4d5a = uStack_80;
                                          _DAT_10d8_4d5c = uStack_7e;
                                          DAT_10d8_4d5e = uStack_7c;
                                          DAT_10d8_3d0a = local_7b;
                                          DAT_10d8_3d0c = local_79;
                                          DAT_10d8_0096 = local_77;
                                          DAT_10d8_023a = local_75;
                                          DAT_10d8_0238 = local_73;
                                          DAT_10d8_074e = local_71;
                                          DAT_10d8_0388 = local_69;
                                          DAT_10d8_038a = local_67;
                                        }
                                        DAT_10d8_4d66 = local_65;
                                        DAT_10d8_00b2 = local_6f;
                                        DAT_10d8_4d68 = local_6d;
                                        DAT_10d8_4d6a = local_6b;
                                        iVar11 = FUN_1010_0522(local_10,local_2f2,local_2f0,0);
                                        local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                        if (iVar11 == 0) {
                                          iVar11 = FUN_1010_01fa((undefined2 *)&DAT_10d8_4f1e,10,1,
                                                                 local_10);
                                          local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                          if (iVar11 == 1) {
                                            iVar11 = FUN_1010_01fa((undefined2 *)&DAT_10d8_4dec,2,1,
                                                                   local_10);
                                            local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16)
                                            ;
                                            if (iVar11 == 1) {
                                              if (DAT_10d8_4dec != (undefined2 *)0x0) {
                                                iVar11 = FUN_1010_01fa(&local_2a,0xe,1,local_10);
                                                local_16 = CONCAT22(local_16._2_2_,
                                                                    (undefined2)local_16);
                                                if (iVar11 != 1) goto LAB_1098_1624;
                                                iVar11 = 0xe;
                                                local_28 = local_2a;
                                                if (1 < local_2a) {
                                                  iVar11 = local_2a * 10 + 4;
                                                }
                                                DAT_10d8_4dec =
                                                     (undefined2 *)FUN_1040_1f56(iVar11,0x42);
                                                local_6 = (uint *)*DAT_10d8_4dec;
                                                puVar12 = &local_2a;
                                                puVar19 = local_6;
                                                for (iVar11 = 7; iVar11 != 0; iVar11 = iVar11 + -1)
                                                {
                                                  puVar5 = puVar19;
                                                  puVar19 = puVar19 + 1;
                                                  puVar1 = puVar12;
                                                  puVar12 = puVar12 + 1;
                                                  *puVar5 = *puVar1;
                                                }
                                                if (1 < local_2a) {
                                                  iVar11 = FUN_1010_01fa(local_6 + 7,10,local_2a - 1
                                                                         ,local_10);
                                                  local_16 = CONCAT22(local_16._2_2_,
                                                                      (undefined2)local_16);
                                                  if (iVar11 - local_2a != -1) goto LAB_1098_1624;
                                                }
                                              }
                                              iVar11 = local_10;
                                              if (local_1c == 0) {
                                                iVar11 = FUN_1010_0522(local_10,local_2ee,local_2ec,
                                                                       0);
                                                local_16 = CONCAT22(local_16._2_2_,
                                                                    (undefined2)local_16);
                                                if (iVar11 == 0) {
                                                  iVar8 = FUN_1010_01fa(0x42a,0xe,0xc,local_10);
                                                  iVar11 = local_10;
                                                  local_16 = CONCAT22(local_16._2_2_,
                                                                      (undefined2)local_16);
                                                  if (iVar8 == 0xc) {
                                                    local_c = (undefined2 *)0x0;
                                                    iVar8 = 0x42a;
                                                    do {
                                                      if (*(int *)(iVar8 + 10) != 0) {
                                                        iVar7 = FUN_1098_1ca0(iVar11);
                                                        *(int *)(iVar8 + 10) = iVar7;
                                                        local_16 = CONCAT22(local_16._2_2_,
                                                                            (undefined2)local_16);
                                                        if (iVar7 == 0) goto LAB_1098_1624;
                                                      }
                                                      if (*(int *)(iVar8 + 0xc) != 0) {
                                                        iVar7 = FUN_1098_1a1c(0,iVar11);
                                                        *(int *)(iVar8 + 0xc) = iVar7;
                                                        local_16 = CONCAT22(local_16._2_2_,
                                                                            (undefined2)local_16);
                                                        if (iVar7 == 0) goto LAB_1098_1624;
                                                      }
                                                      iVar8 = iVar8 + 0xe;
                                                      local_c = (undefined2 *)((int)local_c + 1);
                                                    } while ((int)local_c < 0xc);
                                                    goto LAB_1098_1296;
                                                  }
                                                }
                                              }
                                              else {
LAB_1098_1296:
                                                iVar8 = FUN_1010_0522(iVar11,local_2ea,local_2e8,0);
                                                local_16 = CONCAT22(local_16._2_2_,
                                                                    (undefined2)local_16);
                                                if (iVar8 == 0) {
                                                  iVar8 = FUN_1010_01fa(local_3c8,0xc6,1,iVar11);
                                                  local_16 = CONCAT22(local_16._2_2_,
                                                                      (undefined2)local_16);
                                                  if (iVar8 == 1) {
                                                    uVar21 = FUN_1008_0d4c(local_3c8);
                                                    uVar9 = (uint)((ulong)uVar21 >> 0x10);
                                                    if ((int)uVar21 != 0) {
                                                      if (local_1c == 0) {
                                                        iVar8 = FUN_1010_0522(iVar11,local_2e6,
                                                                              local_2e4,0);
                                                        local_16 = CONCAT22(local_16._2_2_,
                                                                            (undefined2)local_16);
                                                        if (iVar8 == 0) {
                                                          iVar8 = FUN_1010_01fa(local_282,4,0x1d,
                                                                                iVar11);
                                                          local_16 = CONCAT22(local_16._2_2_,
                                                                              (undefined2)local_16);
                                                          if (iVar8 == 0x1d) {
                                                            iVar8 = FUN_1010_01fa(0x3d96,0x24,0x1c,
                                                                                  iVar11);
                                                            local_16 = CONCAT22(local_16._2_2_,
                                                                                (undefined2)local_16
                                                                               );
                                                            if (iVar8 == 0x1c) {
                                                              iVar8 = 0x1010;
                                                              iVar11 = FUN_1010_01fa(0x4f48,4,0x1c,
                                                                                     iVar11);
                                                              if (iVar11 == 0x1c) {
                                                                local_c = (undefined2 *)0x0;
                                                                piVar14 = (int *)&DAT_10d8_3d9c;
                                                                local_e = local_282;
LAB_1098_1366:
                                                                if (local_e[1] == 0 && *local_e == 0
                                                                   ) {
                                                                  *piVar14 = 0;
                                                                  piVar14[1] = 0;
                                                                  uVar9 = 0;
                                                                }
                                                                else {
                                                                  local_12 = piVar14;
                                                                  local_6 = local_e;
                                                                  puVar12 = local_e;
                                                                  local_8 = local_c;
                                                                  do {
                                                                    local_8 = (undefined2 *)
                                                                              ((int)local_8 + 1);
                                                                    puVar13 = puVar12 + 2;
                                                                    puVar19 = puVar12 + 3;
                                                                    puVar12 = puVar13;
                                                                  } while (*puVar19 == 0 &&
                                                                           *puVar13 == 0);
                                                                  local_a = local_282[(int)local_8 *
                                                                                      2] - *local_e;
                                                                  if (DAT_10d8_4d74 == 0) {
                                                                    uVar20 = 0x42;
                                                                    iVar24 = GLOBALALLOC(iVar8,
                                                  local_a,0);
                                                  piVar14 = local_12;
                                                  iVar8 = 0x32f0;
                                                  if (iVar24 != 0) {
                                                    *local_12 = iVar24;
                                                    local_12[1] = 0;
                                                    lVar22 = GLOBALLOCK(0x32f0,iVar24,uVar20);
                                                    local_16 = lVar22;
                                                    if (lVar22 == 0) {
                                                      *piVar14 = 0;
                                                      iVar8 = 0x32f0;
                                                      GLOBALFREE(0x32f0,iVar24);
                                                      uVar9 = extraout_DX;
                                                      goto LAB_1098_142a;
                                                    }
                                                    iVar11 = FUN_1098_1d1e(local_10,local_a,lVar22);
                                                    if (iVar11 == 0) {
                                                      GLOBALUNLOCK(0x32f0,iVar24);
                                                      FUN_1098_225a();
                                                      FUN_1098_2df2();
                                                      goto LAB_1098_1624;
                                                    }
                                                    iVar8 = 0x32f0;
                                                    GLOBALUNLOCK(0x32f0,iVar24);
                                                    uVar9 = extraout_DX_00;
                                                    goto LAB_1098_142a;
                                                  }
                                                  }
                                                  piVar14 = local_12;
                                                  *local_12 = 0;
                                                  iVar24 = iVar8;
                                                  uVar21 = FUN_1098_2d26(local_a,local_10);
                                                  uVar9 = (uint)((ulong)uVar21 >> 0x10);
                                                  piVar14[1] = (int)uVar21;
                                                  }
LAB_1098_142a:
                                                  piVar14 = piVar14 + 0x12;
                                                  local_c = (undefined2 *)((int)local_c + 1);
                                                  local_e = local_e + 2;
                                                  if (local_212 <= local_e) goto LAB_1098_1440;
                                                  goto LAB_1098_1366;
                                                  }
                                                  }
                                                  }
                                                  }
                                                  }
                                                  else {
LAB_1098_1440:
                                                    iVar24 = FUN_1010_0522(local_10,local_2e2,
                                                                           local_2e0,0,iVar24);
                                                    if (iVar24 == 0) {
                                                      iVar24 = FUN_1010_01fa(0x40c,2,1,local_10);
                                                      if (iVar24 == 1) {
                                                        if (DAT_10d8_040c != (undefined2 *)0x0) {
                                                          iVar24 = FUN_1010_01fa(&local_38,0xe,1,
                                                                                 local_10);
                                                          if (iVar24 != 1) goto LAB_1098_1624;
                                                          iVar24 = 0xe;
                                                          local_36 = local_38;
                                                          if (1 < local_38) {
                                                            iVar24 = local_38 * 10 + 4;
                                                          }
                                                          puVar23 = (undefined2 *)
                                                                    FUN_1040_1f56(iVar24,0x42);
                                                          uVar9 = (uint)((ulong)puVar23 >> 0x10);
                                                          DAT_10d8_040c = (undefined2 *)puVar23;
                                                          local_6 = (uint *)*DAT_10d8_040c;
                                                          puVar12 = &local_38;
                                                          puVar19 = local_6;
                                                          for (iVar24 = 7; iVar24 != 0;
                                                              iVar24 = iVar24 + -1) {
                                                            puVar5 = puVar19;
                                                            puVar19 = puVar19 + 1;
                                                            puVar1 = puVar12;
                                                            puVar12 = puVar12 + 1;
                                                            *puVar5 = *puVar1;
                                                          }
                                                          if (1 < local_38) {
                                                            iVar24 = FUN_1010_01fa(local_6 + 7,10,
                                                                                   local_38 - 1,
                                                                                   local_10);
                                                            if (iVar24 - local_38 != -1)
                                                            goto LAB_1098_1624;
                                                          }
                                                        }
                                                        iVar24 = FUN_1010_01fa(0x40e,2,1,local_10);
                                                        if (iVar24 == 1) {
                                                          if (DAT_10d8_040e != (undefined2 *)0x0) {
                                                            iVar24 = FUN_1010_01fa(&local_46,0xe,1,
                                                                                   local_10);
                                                            if (iVar24 != 1) goto LAB_1098_1624;
                                                            iVar24 = 0xe;
                                                            local_44 = local_46;
                                                            if (1 < local_46) {
                                                              iVar24 = local_46 * 10 + 4;
                                                            }
                                                            puVar23 = (undefined2 *)
                                                                      FUN_1040_1f56(iVar24,0x42);
                                                            uVar9 = (uint)((ulong)puVar23 >> 0x10);
                                                            DAT_10d8_040e = (undefined2 *)puVar23;
                                                            local_6 = (uint *)*DAT_10d8_040e;
                                                            puVar12 = &local_46;
                                                            puVar19 = local_6;
                                                            for (iVar24 = 7; iVar24 != 0;
                                                                iVar24 = iVar24 + -1) {
                                                              puVar5 = puVar19;
                                                              puVar19 = puVar19 + 1;
                                                              puVar1 = puVar12;
                                                              puVar12 = puVar12 + 1;
                                                              *puVar5 = *puVar1;
                                                            }
                                                            if (1 < local_46) {
                                                              iVar24 = FUN_1010_01fa(local_6 + 7,10,
                                                                                     local_46 - 1,
                                                                                     local_10);
                                                              if (iVar24 - local_46 != -1)
                                                              goto LAB_1098_1624;
                                                            }
                                                          }
                                                          FUN_1010_00bc(local_10);
                                                          if (local_2ff == '\0') {
                                                            if (local_1c == 0) {
                                                              local_8 = (undefined2 *)&DAT_10d8_4e34
                                                              ;
                                                              FUN_1010_0932((undefined1 *)
                                                                            &DAT_10d8_4e41,
                                                                            (undefined1 *)
                                                                            &DAT_10d8_4e3e,0xe);
                                                              FUN_1010_0932((undefined1 *)
                                                                            &DAT_10d8_4e36,0x4e37,6)
                                                              ;
                                                              if ((DAT_10d8_4000 == 0) &&
                                                                 (DAT_10d8_4002 == 0)) {
                                                                DAT_10d8_4e40 = 0;
                                                              }
                                                              else {
                                                                DAT_10d8_4e40 = 1;
                                                              }
                                                              if ((DAT_10d8_3fb8 == 0) &&
                                                                 (DAT_10d8_3fba == 0)) {
                                                                DAT_10d8_4e3f = 0;
                                                              }
                                                              else {
                                                                DAT_10d8_4e3f = 1;
                                                              }
                                                              DAT_10d8_4e3e = DAT_10d8_4e3d;
                                                              if ((DAT_10d8_3f28 == 0) &&
                                                                 (DAT_10d8_3f2a == 0)) {
                                                                DAT_10d8_4e3d = 0;
                                                              }
                                                              else {
                                                                DAT_10d8_4e3d = 1;
                                                              }
                                                              local_6 = (uint *)0x3eda;
                                                              if ((DAT_10d8_3ee0 == 0) &&
                                                                 (DAT_10d8_3ee2 == 0)) {
                                                                DAT_10d8_4e3c = 0;
                                                              }
                                                              else {
                                                                DAT_10d8_4e3c = 1;
                                                              }
                                                            }
                                                            FUN_1040_1afe(1,1,0x14);
                                                            DAT_10d8_4d66 = 1;
                                                            uVar9 = extraout_DX_01;
                                                          }
                                                          if (local_1c == 0) {
                                                            uVar20 = 0x1088;
                                                            FUN_1088_21aa();
                                                            uVar10 = FUN_1098_1ffc();
                                                            uVar9 = uVar9 | uVar10;
                                                            if (uVar9 == 0) {
                                                              iVar24 = FUN_1098_2876();
                                                              if (uVar9 == 0 && iVar24 == 0) {
                                                                FUN_1038_09d0(DAT_10d8_0096);
                                                                local_1a = 0;
                                                                local_18 = 0;
                                                                uVar20 = 0x1040;
                                                                FUN_1040_072a(1,&local_1a,&local_18)
                                                                ;
                                                                DAT_10d8_4e22 = (undefined1)local_18
                                                                ;
                                                                DAT_10d8_4e23 = (undefined1)local_1a
                                                                ;
                                                              }
                                                            }
                                                            SETSCROLLRANGE(uVar20,0,DAT_10d8_0388 -
                                                                                    DAT_10d8_4e6e,0,
                                                                           1);
                                                            SETSCROLLRANGE(0x32f0,0,DAT_10d8_038a -
                                                                                    DAT_10d8_4a64,0,
                                                                           0);
                                                            SETSCROLLPOS(0x32f0,1,DAT_10d8_4cee,1);
                                                            SETSCROLLPOS(0x32f0,1,DAT_10d8_3d92,0);
                                                            FUN_1028_0464(1,DAT_10d8_4e23,
                                                                          DAT_10d8_4e22);
                                                            INVALIDATERECT(0x1028,1,0,0,
                                                                           DAT_10d8_4fc6);
                                                            FUN_1000_1b60(1);
                                                          }
                                                          else {
                                                            FUN_1038_0000();
                                                            FUN_1038_07d4(0,0,0);
                                                            FUN_1000_1e7a(1);
                                                            FUN_1070_1bbe(1,1,DAT_10d8_4fc6);
                                                          }
                                                          FUN_10d0_049e();
                                                          uVar20 = 0x1090;
                                                          FUN_1090_1e5c();
                                                          pcVar16 = local_11e;
                                                          uVar9 = 0xffff;
                                                          do {
                                                            if (uVar9 == 0) break;
                                                            uVar9 = uVar9 - 1;
                                                            pcVar2 = pcVar16;
                                                            pcVar16 = pcVar16 + 1;
                                                          } while (*pcVar2 != '\0');
                                                          uVar9 = ~uVar9;
                                                          pcVar16 = pcVar16 + -uVar9;
                                                          pcVar15 = (char *)&DAT_10d8_49c8;
                                                          for (uVar10 = uVar9 >> 1; uVar10 != 0;
                                                              uVar10 = uVar10 - 1) {
                                                            pcVar4 = pcVar15;
                                                            pcVar15 = pcVar15 + 2;
                                                            pcVar2 = pcVar16;
                                                            pcVar16 = pcVar16 + 2;
                                                            *(undefined2 *)pcVar4 =
                                                                 *(undefined2 *)pcVar2;
                                                          }
                                                          for (uVar9 = (uint)((uVar9 & 1) != 0);
                                                              uVar9 != 0; uVar9 = uVar9 - 1) {
                                                            pcVar4 = pcVar15;
                                                            pcVar15 = pcVar15 + 1;
                                                            pcVar2 = pcVar16;
                                                            pcVar16 = pcVar16 + 1;
                                                            *pcVar4 = *pcVar2;
                                                          }
LAB_1098_0eb3:
                                                          SETCURSOR(uVar20,DAT_10d8_3d82);
                                                          SHOWCURSOR(0x32f0,0);
                                                          return;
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
        }
      }
LAB_1098_1624:
      FUN_1048_0000(local_11e,0x1de);
      FUN_1010_00bc(local_10);
      SETCURSOR(0x1010,DAT_10d8_3d82);
      uVar20 = 0x32f0;
      SHOWCURSOR(0x32f0,0);
      goto LAB_1098_1802;
    }
  }
  uVar20 = 0x1048;
  FUN_1048_0000(local_11e,0x213);
LAB_1098_1802:
  MESSAGEBOX(uVar20,0,0xb8,0x10d8,local_11e,unaff_SS);
  return;
}


