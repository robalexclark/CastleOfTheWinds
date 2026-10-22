// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:0ba6; signature and types are provisional.
// Calls: [FUN_1010_0724, FUN_1010_00bc, FUN_1008_0d4c, USER::LOADICON, FUN_10b0_1ba0, FUN_1010_01e0, FUN_1050_0694, KERNEL::LSTRCPY, FUN_1058_1b00, FUN_1010_01fa, FUN_10b0_191c, KERNEL::GLOBALLOCK, USER::SHOWCURSOR, KERNEL::GLOBALUNLOCK, FUN_10b0_2cf2, FUN_1058_1f58, FUN_10b0_2776, FUN_1028_04c4, COMMDLG::GETOPENFILENAME, FUN_10b0_1efc, KERNEL::LOCALUNLOCK, KERNEL::GLOBALALLOC, FUN_10b0_2c26, FUN_1000_1b7c, FUN_10b0_215a, KERNEL::GLOBALFREE, FUN_1008_350c, FUN_1030_0e16, FUN_10b0_1c1e, USER::SETSCROLLPOS, KERNEL::LOCALLOCK, FUN_1008_35b8, FUN_1058_0724, FUN_1040_0444, FUN_1000_1e96, USER::MESSAGEBOX, FUN_1010_0522, USER::SETCURSOR, FUN_1010_0932, FUN_10a0_212a, FUN_1060_0000, USER::SETSCROLLRANGE, USER::INVALIDATERECT, FUN_10a8_1e5c, FUN_1058_1fac]
// Callers: [WNDPROC]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

void __cdecl16far FUN_10b0_0ba6(void)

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
  uint *puVar18;
  undefined1 *puVar19;
  undefined2 uVar20;
  undefined2 unaff_SS;
  long lVar21;
  undefined2 *puVar22;
  undefined4 uVar23;
  int iVar24;
  undefined1 local_3ae [198];
  int local_2e8;
  char local_2e6;
  char local_2e5;
  undefined2 local_2e0;
  undefined2 local_2de;
  undefined2 local_2dc;
  undefined2 local_2da;
  undefined2 local_2d8;
  undefined2 local_2d6;
  undefined2 local_2d4;
  undefined2 local_2d2;
  undefined2 local_2d0;
  undefined2 local_2ce;
  undefined2 local_2cc;
  undefined2 local_2ca;
  undefined2 local_2c8;
  undefined2 local_2c6;
  uint local_268 [44];
  uint local_210 [2];
  undefined1 local_20c [158];
  char local_16e [82];
  char local_11c [80];
  undefined2 local_cc;
  undefined2 local_ca;
  undefined2 local_c8;
  undefined2 local_c4;
  undefined2 local_c2;
  undefined2 local_b8;
  undefined2 local_b6;
  char *local_b4;
  undefined2 local_84 [2];
  undefined2 local_80;
  undefined2 uStack_7e;
  undefined2 uStack_7c;
  undefined1 uStack_7a;
  undefined2 local_79;
  undefined2 local_77;
  undefined2 local_75;
  undefined2 local_73;
  undefined2 local_71;
  undefined2 local_6f;
  undefined2 local_6d;
  undefined2 local_6b;
  undefined2 local_69;
  int local_67;
  int local_65;
  undefined2 local_63;
  uint local_44;
  uint local_42;
  uint local_36;
  uint local_34;
  uint local_28;
  uint local_26;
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
  uStack_4 = 0x10f8;
  local_8 = (undefined2 *)FUN_1058_1f58(0x30,0x42);
  if (local_8 != (undefined2 *)0x0) {
    local_6 = (uint *)LOCALLOCK(0x1058,local_8);
    LSTRCPY(0x2cf0,0x1e5,0x2cf0,local_6);
    uVar9 = 0xffff;
    puVar12 = local_6;
    do {
      if (uVar9 == 0) break;
      uVar9 = uVar9 - 1;
      pcVar2 = (char *)puVar12;
      puVar12 = (uint *)((int)puVar12 + 1);
    } while (*pcVar2 != '\0');
    local_6 = (uint *)((int)local_6 + ~uVar9);
    iVar24 = 0x10f8;
    LSTRCPY(0x2cf0,0x1df,0x2cf0,local_6);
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
    pcVar15 = (char *)&DAT_10f8_48c2;
    pcVar16 = local_11c;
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
    if (DAT_10f8_48c2 == '\0') {
      local_16e[2] = 0;
    }
    else {
      pcVar16 = (char *)&DAT_10f8_48c2;
      pcVar15 = local_16e;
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
      pcVar16 = local_16e + 2;
      uVar9 = 0xffff;
      do {
        if (uVar9 == 0) break;
        uVar9 = uVar9 - 1;
        pcVar2 = pcVar16;
        pcVar16 = pcVar16 + 1;
      } while (*pcVar2 != '\0');
      for (pcVar16 = local_16e + ~uVar9; (local_16e + 2 < pcVar16 && (*pcVar16 != '\\'));
          pcVar16 = pcVar16 + -1) {
      }
      *pcVar16 = '\0';
      if (local_16e + 2 < pcVar16) {
        pcVar16 = pcVar16 + 1;
        pcVar15 = local_11c;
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
    puVar17 = &local_cc;
    for (iVar11 = 0x48; iVar11 != 0; iVar11 = iVar11 + -1) {
      puVar22 = puVar17;
      puVar17 = (undefined2 *)((int)puVar17 + 1);
      *(undefined1 *)puVar22 = 0;
    }
    local_cc = 0x48;
    local_ca = 0;
    local_c8 = DAT_10f8_4cc0;
    local_c4 = *puVar6;
    local_c2 = 0x10f8;
    local_b8 = 1;
    local_b6 = 0;
    local_b4 = local_11c;
    FUN_1060_0000(local_20c,0x400);
    iVar11 = GETOPENFILENAME(0x1060,&local_cc);
    if (iVar11 == 0) {
      if (puVar6 == (undefined2 *)0x0) {
        return;
      }
      LOCALUNLOCK(0x2cf0,puVar6);
      FUN_1058_1fac(puVar6);
      return;
    }
    if (puVar6 != (undefined2 *)0x0) {
      LOCALUNLOCK(0x2cf0,puVar6);
      FUN_1058_1fac(puVar6);
    }
    local_10 = FUN_1010_01e0(local_11c,0x842);
    if (local_10 != 0) {
      if (DAT_10f8_4eb6 == '\x01') {
        DAT_10f8_4d8e._0_1_ = 0;
        FUN_1000_1e96(4);
        FUN_1008_35b8();
      }
      FUN_1010_0724(local_10,0,0,0x1000);
      SHOWCURSOR(0x1010,1);
      SETCURSOR(0x2cf0,DAT_10f8_3d76);
      iVar11 = FUN_1010_01fa(&local_2e8,0x80,1,local_10);
      if ((((iVar11 == 1) &&
           (local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16), local_2e8 == 0x7776)) &&
          (local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16), local_2e6 == '\x01')) &&
         ((local_2e5 == '\x01' ||
          (local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16), local_2e5 == '\0')))) {
        iVar11 = FUN_1010_0522(local_10,local_2e0,local_2de,0);
        local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
        if (iVar11 == 0) {
          uVar20 = 0x1010;
          iVar11 = FUN_1010_01fa((undefined2 *)&DAT_10f8_4ce8,0x80,1,local_10);
          local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
          if (iVar11 == 1) {
            if (DAT_10f8_4d23 != '\0') {
              uVar20 = 0x1030;
              DAT_10f8_4d24 = FUN_1030_0e16(local_11c,(undefined1 *)&DAT_10f8_418e);
              if (DAT_10f8_4d24 == 0) {
                DAT_10f8_4d23 = '\0';
                DAT_10f8_418e = 0;
              }
            }
            if (DAT_10f8_4d23 == '\0') {
              DAT_10f8_4d24 = LOADICON(uVar20,0x144 - (uint)(DAT_10f8_4d22 == '\0'),0);
            }
            FUN_1008_350c();
            iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10f8_40ae,1,0x50,local_10);
            local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
            if (iVar11 == 0x50) {
              iVar11 = FUN_1010_01fa((undefined2 *)&DAT_10f8_4918,2,0x20,local_10);
              local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
              if (iVar11 == 0x20) {
                iVar11 = FUN_1010_01fa(0x90,6,1,local_10);
                local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                if (iVar11 == 1) {
                  iVar11 = FUN_1010_01fa((undefined2 *)&DAT_10f8_4d70,6,4,local_10);
                  local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                  if (iVar11 == 4) {
                    iVar11 = FUN_1010_01fa(0x63a,0xc,0x28,local_10);
                    local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                    if (iVar11 == 0x28) {
                      iVar11 = FUN_1010_01fa(0x81c,2,10,local_10);
                      local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                      if (iVar11 == 10) {
                        iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10f8_418e,1,0x50,local_10);
                        local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                        if (iVar11 == 0x50) {
                          DAT_10f8_4dea = FUN_10b0_191c(0,local_10);
                          local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                          if (DAT_10f8_4dea != 0) {
                            iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10f8_4100,3,1,local_10);
                            local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                            if (iVar11 == 1) {
                              iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10f8_3d7c,5,1,local_10);
                              local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                              if (iVar11 == 1) {
                                iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10f8_3d81,1,1,local_10);
                                local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                if (iVar11 == 1) {
                                  iVar11 = FUN_1010_01fa((undefined1 *)&DAT_10f8_3d6c,6,1,local_10);
                                  local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                  if (iVar11 == 1) {
                                    iVar11 = FUN_1010_0522(local_10,local_2dc,local_2da,0);
                                    local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                    if (iVar11 == 0) {
                                      iVar11 = FUN_1010_01fa(local_84,0x40,1,local_10);
                                      local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                      if (iVar11 == 1) {
                                        _DAT_10f8_4eb6 = local_84[0];
                                        _DAT_10f8_4c52 = local_80;
                                        _DAT_10f8_4c54 = uStack_7e;
                                        _DAT_10f8_4c56 = uStack_7c;
                                        DAT_10f8_4c58 = uStack_7a;
                                        DAT_10f8_3cfa = local_79;
                                        DAT_10f8_3cfc = local_77;
                                        DAT_10f8_0096 = local_75;
                                        DAT_10f8_032c = local_73;
                                        DAT_10f8_032a = local_71;
                                        DAT_10f8_0830 = local_6f;
                                        DAT_10f8_0480 = local_67;
                                        DAT_10f8_0482 = local_65;
                                        DAT_10f8_4c60 = local_63;
                                        DAT_10f8_00b2 = local_6d;
                                        DAT_10f8_4c62 = local_6b;
                                        DAT_10f8_4c64 = local_69;
                                        iVar11 = FUN_1010_0522(local_10,local_2d8,local_2d6,0);
                                        local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                        if (iVar11 == 0) {
                                          iVar11 = FUN_1010_01fa((undefined2 *)&DAT_10f8_4e1e,10,1,
                                                                 local_10);
                                          local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16);
                                          if (iVar11 == 1) {
                                            iVar11 = FUN_1010_01fa((undefined2 *)&DAT_10f8_4ce6,2,1,
                                                                   local_10);
                                            local_16 = CONCAT22(local_16._2_2_,(undefined2)local_16)
                                            ;
                                            if (iVar11 == 1) {
                                              if (DAT_10f8_4ce6 != (undefined2 *)0x0) {
                                                iVar11 = FUN_1010_01fa(&local_28,0xe,1,local_10);
                                                local_16 = CONCAT22(local_16._2_2_,
                                                                    (undefined2)local_16);
                                                if (iVar11 != 1) goto LAB_10b0_16c8;
                                                iVar11 = 0xe;
                                                local_26 = local_28;
                                                if (1 < local_28) {
                                                  iVar11 = local_28 * 10 + 4;
                                                }
                                                DAT_10f8_4ce6 =
                                                     (undefined2 *)FUN_1058_1f58(iVar11,0x42);
                                                local_6 = (uint *)*DAT_10f8_4ce6;
                                                puVar12 = &local_28;
                                                puVar18 = local_6;
                                                for (iVar11 = 7; iVar11 != 0; iVar11 = iVar11 + -1)
                                                {
                                                  puVar5 = puVar18;
                                                  puVar18 = puVar18 + 1;
                                                  puVar1 = puVar12;
                                                  puVar12 = puVar12 + 1;
                                                  *puVar5 = *puVar1;
                                                }
                                                if (1 < local_28) {
                                                  iVar11 = FUN_1010_01fa(local_6 + 7,10,local_28 - 1
                                                                         ,local_10);
                                                  local_16 = CONCAT22(local_16._2_2_,
                                                                      (undefined2)local_16);
                                                  if (iVar11 - local_28 != -1) goto LAB_10b0_16c8;
                                                }
                                              }
                                              iVar11 = FUN_1010_0522(local_10,local_2d4,local_2d2,0)
                                              ;
                                              local_16 = CONCAT22(local_16._2_2_,
                                                                  (undefined2)local_16);
                                              if (iVar11 == 0) {
                                                iVar7 = FUN_1010_01fa(0x522,0xe,10,local_10);
                                                iVar11 = local_10;
                                                local_16 = CONCAT22(local_16._2_2_,
                                                                    (undefined2)local_16);
                                                if (iVar7 == 10) {
                                                  local_c = (undefined2 *)0x0;
                                                  iVar7 = 0x522;
                                                  do {
                                                    if (*(int *)(iVar7 + 10) != 0) {
                                                      iVar8 = FUN_10b0_1ba0(iVar11);
                                                      *(int *)(iVar7 + 10) = iVar8;
                                                      local_16 = CONCAT22(local_16._2_2_,
                                                                          (undefined2)local_16);
                                                      if (iVar8 == 0) goto LAB_10b0_16c8;
                                                    }
                                                    if (*(int *)(iVar7 + 0xc) != 0) {
                                                      iVar8 = FUN_10b0_191c(0,iVar11);
                                                      *(int *)(iVar7 + 0xc) = iVar8;
                                                      local_16 = CONCAT22(local_16._2_2_,
                                                                          (undefined2)local_16);
                                                      if (iVar8 == 0) goto LAB_10b0_16c8;
                                                    }
                                                    iVar7 = iVar7 + 0xe;
                                                    local_c = (undefined2 *)((int)local_c + 1);
                                                  } while ((int)local_c < 10);
                                                  iVar7 = FUN_1010_0522(iVar11,local_2d0,local_2ce,0
                                                                       );
                                                  local_16 = CONCAT22(local_16._2_2_,
                                                                      (undefined2)local_16);
                                                  if (iVar7 == 0) {
                                                    iVar7 = FUN_1010_01fa(local_3ae,0xc6,1,iVar11);
                                                    local_16 = CONCAT22(local_16._2_2_,
                                                                        (undefined2)local_16);
                                                    if (iVar7 == 1) {
                                                      iVar7 = FUN_1008_0d4c(local_3ae);
                                                      local_16 = CONCAT22(local_16._2_2_,
                                                                          (undefined2)local_16);
                                                      if (iVar7 != 0) {
                                                        iVar7 = FUN_1010_0522(iVar11,local_2cc,
                                                                              local_2ca,0);
                                                        local_16 = CONCAT22(local_16._2_2_,
                                                                            (undefined2)local_16);
                                                        if (iVar7 == 0) {
                                                          iVar7 = FUN_1010_01fa(local_268,4,0x17,
                                                                                iVar11);
                                                          local_16 = CONCAT22(local_16._2_2_,
                                                                              (undefined2)local_16);
                                                          if (iVar7 == 0x17) {
                                                            iVar7 = FUN_1010_01fa(0x3d86,0x24,0x16,
                                                                                  iVar11);
                                                            local_16 = CONCAT22(local_16._2_2_,
                                                                                (undefined2)local_16
                                                                               );
                                                            if (iVar7 == 0x16) {
                                                              iVar7 = 0x1010;
                                                              iVar11 = FUN_1010_01fa(0x4e48,4,0x16,
                                                                                     iVar11);
                                                              if (iVar11 == 0x16) {
                                                                local_c = (undefined2 *)0x0;
                                                                piVar14 = (int *)&DAT_10f8_3d8c;
                                                                local_e = local_268;
LAB_10b0_12da:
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
                                                                    puVar18 = puVar12 + 3;
                                                                    puVar12 = puVar13;
                                                                  } while (*puVar18 == 0 &&
                                                                           *puVar13 == 0);
                                                                  local_a = local_268[(int)local_8 *
                                                                                      2] - *local_e;
                                                                  if (DAT_10f8_4c6e == 0) {
                                                                    uVar20 = 0x42;
                                                                    iVar24 = GLOBALALLOC(iVar7,
                                                  local_a,0);
                                                  piVar14 = local_12;
                                                  iVar7 = 0x2cf0;
                                                  if (iVar24 != 0) {
                                                    *local_12 = iVar24;
                                                    local_12[1] = 0;
                                                    lVar21 = GLOBALLOCK(0x2cf0,iVar24,uVar20);
                                                    local_16 = lVar21;
                                                    if (lVar21 != 0) {
                                                      iVar11 = FUN_10b0_1c1e(local_10,local_a,lVar21
                                                                            );
                                                      if (iVar11 != 0) {
                                                        iVar7 = 0x2cf0;
                                                        GLOBALUNLOCK(0x2cf0,iVar24);
                                                        uVar9 = extraout_DX_00;
                                                        goto LAB_10b0_139e;
                                                      }
                                                      GLOBALUNLOCK(0x2cf0,iVar24);
                                                      FUN_10b0_215a();
                                                      FUN_10b0_2cf2();
                                                      goto LAB_10b0_16c8;
                                                    }
                                                    *piVar14 = 0;
                                                    iVar7 = 0x2cf0;
                                                    GLOBALFREE(0x2cf0,iVar24);
                                                    uVar9 = extraout_DX;
                                                    goto LAB_10b0_139e;
                                                  }
                                                  }
                                                  piVar14 = local_12;
                                                  *local_12 = 0;
                                                  iVar24 = iVar7;
                                                  uVar23 = FUN_10b0_2c26(local_a,local_10);
                                                  uVar9 = (uint)((ulong)uVar23 >> 0x10);
                                                  piVar14[1] = (int)uVar23;
                                                  }
LAB_10b0_139e:
                                                  piVar14 = piVar14 + 0x12;
                                                  local_c = (undefined2 *)((int)local_c + 1);
                                                  local_e = local_e + 2;
                                                  if (local_210 <= local_e) goto LAB_10b0_13b4;
                                                  goto LAB_10b0_12da;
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
      }
      goto LAB_10b0_16c8;
    }
  }
  uVar20 = 0x1060;
  FUN_1060_0000(local_11c,0x213);
  goto LAB_10b0_1702;
LAB_10b0_13b4:
  iVar24 = FUN_1010_0522(local_10,local_2c8,local_2c6,0,iVar24);
  if (iVar24 == 0) {
    iVar24 = FUN_1010_01fa(0x504,2,1,local_10);
    if (iVar24 == 1) {
      if (DAT_10f8_0504 != (undefined2 *)0x0) {
        iVar24 = FUN_1010_01fa(&local_36,0xe,1,local_10);
        if (iVar24 != 1) goto LAB_10b0_16c8;
        iVar24 = 0xe;
        local_34 = local_36;
        if (1 < local_36) {
          iVar24 = local_36 * 10 + 4;
        }
        puVar22 = (undefined2 *)FUN_1058_1f58(iVar24,0x42);
        uVar9 = (uint)((ulong)puVar22 >> 0x10);
        DAT_10f8_0504 = (undefined2 *)puVar22;
        local_6 = (uint *)*DAT_10f8_0504;
        puVar12 = &local_36;
        puVar18 = local_6;
        for (iVar24 = 7; iVar24 != 0; iVar24 = iVar24 + -1) {
          puVar5 = puVar18;
          puVar18 = puVar18 + 1;
          puVar1 = puVar12;
          puVar12 = puVar12 + 1;
          *puVar5 = *puVar1;
        }
        if (1 < local_36) {
          iVar24 = FUN_1010_01fa(local_6 + 7,10,local_36 - 1,local_10);
          if (iVar24 - local_36 != -1) goto LAB_10b0_16c8;
        }
      }
      iVar24 = FUN_1010_01fa(0x506,2,1,local_10);
      if (iVar24 == 1) {
        if (DAT_10f8_0506 == (undefined2 *)0x0) goto LAB_10b0_1527;
        iVar24 = FUN_1010_01fa(&local_44,0xe,1,local_10);
        if (iVar24 == 1) {
          iVar24 = 0xe;
          local_42 = local_44;
          if (1 < local_44) {
            iVar24 = local_44 * 10 + 4;
          }
          puVar22 = (undefined2 *)FUN_1058_1f58(iVar24,0x42);
          uVar9 = (uint)((ulong)puVar22 >> 0x10);
          DAT_10f8_0506 = (undefined2 *)puVar22;
          local_6 = (uint *)*DAT_10f8_0506;
          puVar12 = &local_44;
          puVar18 = local_6;
          for (iVar24 = 7; iVar24 != 0; iVar24 = iVar24 + -1) {
            puVar5 = puVar18;
            puVar18 = puVar18 + 1;
            puVar1 = puVar12;
            puVar12 = puVar12 + 1;
            *puVar5 = *puVar1;
          }
          if (local_44 < 2) {
LAB_10b0_1527:
            FUN_1010_00bc(local_10);
            if (local_2e5 == '\0') {
              local_6 = (uint *)&DAT_10f8_4d2e;
              FUN_1010_0932(0x4d3a,(undefined1 *)&DAT_10f8_4d33,4);
              puVar19 = (undefined1 *)&DAT_10f8_4d33;
              for (iVar24 = 4; iVar24 != 0; iVar24 = iVar24 + -1) {
                puVar3 = puVar19;
                puVar19 = puVar19 + 1;
                *puVar3 = 0;
              }
              if (DAT_10f8_4e82 != 0 || DAT_10f8_4e80 != 0) {
                DAT_10f8_4d33 = 1;
              }
              if (DAT_10f8_4e92 != 0 || DAT_10f8_4e90 != 0) {
                DAT_10f8_4d34 = 1;
              }
              uVar23 = FUN_1058_1b00(0,10,5);
              uVar9 = (uint)((ulong)uVar23 >> 0x10);
              if ((int)uVar23 != 0) {
                DAT_10f8_4d35 = 1;
                DAT_10f8_4d37 = 1;
                DAT_10f8_4d38 = 1;
              }
              if (DAT_10f8_4d30 != '\0') {
                FUN_1058_1b00(1,1,0x14);
                uVar9 = extraout_DX_01;
              }
              DAT_10f8_4c60 = 1;
            }
            uVar20 = 0x10a0;
            FUN_10a0_212a();
            uVar10 = FUN_10b0_1efc();
            uVar9 = uVar9 | uVar10;
            if (uVar9 == 0) {
              iVar24 = FUN_10b0_2776();
              if (uVar9 == 0 && iVar24 == 0) {
                FUN_1050_0694(DAT_10f8_0096);
                local_1a = 0;
                local_18 = 0;
                uVar20 = 0x1058;
                FUN_1058_0724(1,&local_1a,&local_18);
                DAT_10f8_4d1c = (undefined1)local_18;
                DAT_10f8_4d1d = (undefined1)local_1a;
              }
            }
            SETSCROLLRANGE(uVar20,0,DAT_10f8_0480 - DAT_10f8_4d68,0,1);
            SETSCROLLRANGE(0x2cf0,0,DAT_10f8_0482 - DAT_10f8_495e,0,0);
            SETSCROLLPOS(0x2cf0,1,DAT_10f8_4be8,1);
            uVar20 = DAT_10f8_4eae;
            SETSCROLLPOS(0x2cf0,1,DAT_10f8_3d84,0);
            FUN_1040_0444(1,DAT_10f8_4d1d,DAT_10f8_4d1c);
            INVALIDATERECT(0x1040,1,0,0,DAT_10f8_4eae);
            FUN_1000_1b7c(1);
            FUN_1028_04c4(uVar20);
            FUN_10a8_1e5c();
            pcVar16 = local_11c;
            uVar9 = 0xffff;
            do {
              if (uVar9 == 0) break;
              uVar9 = uVar9 - 1;
              pcVar2 = pcVar16;
              pcVar16 = pcVar16 + 1;
            } while (*pcVar2 != '\0');
            uVar9 = ~uVar9;
            pcVar16 = pcVar16 + -uVar9;
            pcVar15 = (char *)&DAT_10f8_48c2;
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
            SETCURSOR(0x10a8,DAT_10f8_3d72);
            SHOWCURSOR(0x2cf0,0);
            return;
          }
          iVar24 = FUN_1010_01fa(local_6 + 7,10,local_44 - 1,local_10);
          if (iVar24 - local_44 == -1) goto LAB_10b0_1527;
        }
      }
    }
  }
LAB_10b0_16c8:
  FUN_1060_0000(local_11c,0x1de);
  FUN_1010_00bc(local_10);
  SETCURSOR(0x1010,DAT_10f8_3d72);
  uVar20 = 0x2cf0;
  SHOWCURSOR(0x2cf0,0);
LAB_10b0_1702:
  MESSAGEBOX(uVar20,0,0xb8,0x10f8,local_11c,unaff_SS);
  return;
}


