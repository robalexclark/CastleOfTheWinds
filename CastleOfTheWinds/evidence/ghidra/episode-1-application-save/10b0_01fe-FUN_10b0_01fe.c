// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:01fe; signature and types are provisional.
// Calls: [FUN_1010_0724, FUN_1010_00bc, FUN_1010_01e0, USER::SETFOCUS, KERNEL::GLOBALLOCK, FUN_10b0_18b2, USER::SHOWCURSOR, FUN_1010_02ea, KERNEL::GLOBALUNLOCK, FUN_1048_0298, FUN_10b0_2b68, USER::SCREENTOCLIENT, FUN_10b0_24c2, FUN_1010_05a4, KERNEL::GLOBALFREE, USER::MESSAGEBOX, FUN_1010_097a, FUN_1010_0522, USER::SETCURSOR, FUN_1010_0932, FUN_10b0_1c8e, FUN_1060_0000, FUN_10b0_2d28, KERNEL::GLOBALSIZE, FUN_1010_09dc, FUN_1010_09b0, FUN_10b0_1724, FUN_10b0_184a, USER::GETWINDOWRECT]
// Callers: [FUN_1038_04a4, FUN_10b0_0000]

/* WARNING: Type propagation algorithm not settling */
/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

undefined2 __stdcall16far FUN_10b0_01fe(char *param_1)

{
  int *piVar1;
  undefined2 *puVar2;
  char *pcVar3;
  undefined2 ****ppppuVar4;
  char *pcVar5;
  undefined2 ****ppppuVar6;
  undefined2 ***pppuVar7;
  int iVar8;
  int iVar9;
  int iVar10;
  uint uVar11;
  uint uVar12;
  undefined2 uVar13;
  undefined2 ****extraout_DX;
  undefined2 ****ppppuVar14;
  int unaff_BP;
  int *piVar15;
  char *pcVar16;
  undefined2 *puVar17;
  undefined2 ****ppppuVar18;
  undefined2 ****ppppuVar19;
  char *pcVar20;
  undefined2 uVar21;
  undefined2 unaff_SS;
  bool bVar22;
  undefined4 uVar23;
  long lVar24;
  undefined2 ***pppuVar25;
  int local_258;
  undefined2 local_256;
  undefined2 local_254;
  undefined2 ***local_252 [96];
  undefined2 local_192;
  undefined1 local_190;
  undefined1 local_18f;
  undefined1 local_18e;
  undefined1 local_18d;
  undefined2 local_18a;
  undefined2 local_188;
  undefined2 local_186;
  undefined2 local_184;
  undefined2 local_182;
  undefined2 ****local_180;
  undefined2 local_17e;
  undefined2 ****local_17c;
  undefined2 local_17a;
  undefined2 ****local_178;
  undefined2 local_176;
  undefined2 ****local_174;
  undefined2 local_172;
  undefined2 ****local_170;
  undefined2 ***local_112 [44];
  undefined2 ***local_ba;
  undefined2 ****local_b8;
  undefined1 local_b6 [80];
  undefined2 local_66 [2];
  undefined2 local_62;
  undefined2 uStack_60;
  undefined2 uStack_5e;
  undefined1 uStack_5c;
  undefined2 local_5b;
  undefined2 local_59;
  int local_57;
  undefined2 local_55;
  undefined2 local_53;
  undefined2 local_51;
  undefined2 local_4f;
  undefined2 local_4d;
  undefined2 ****local_4b;
  undefined2 local_49;
  undefined2 local_47;
  undefined2 local_45;
  undefined2 ***local_26;
  undefined2 ***local_24;
  int local_22;
  int local_20;
  undefined2 local_1e;
  int local_1c;
  int local_1a;
  undefined1 local_17;
  uint local_16;
  undefined4 local_14;
  undefined2 ***local_10;
  undefined2 ****local_e;
  undefined2 ****local_c;
  undefined2 ****local_a;
  undefined2 ****local_8;
  undefined2 ****local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_17 = 0xcc;
  local_1e = 0x32d;
  if (DAT_10f8_4eb6 != '\x01') {
    return 0;
  }
  if (*param_1 == '\0') {
    return 0;
  }
  iVar8 = FUN_1010_097a();
  if (iVar8 == 0) {
    pcVar16 = local_b6;
    uVar11 = 0xffff;
    pcVar20 = param_1;
    do {
      if (uVar11 == 0) break;
      uVar11 = uVar11 - 1;
      pcVar3 = pcVar20;
      pcVar20 = pcVar20 + 1;
    } while (*pcVar3 != '\0');
    uVar11 = ~uVar11;
    pcVar20 = pcVar20 + -uVar11;
    for (uVar12 = uVar11 >> 1; uVar12 != 0; uVar12 = uVar12 - 1) {
      pcVar5 = pcVar16;
      pcVar16 = pcVar16 + 2;
      pcVar3 = pcVar20;
      pcVar20 = pcVar20 + 2;
      *(undefined2 *)pcVar5 = *(undefined2 *)pcVar3;
    }
    for (uVar11 = (uint)((uVar11 & 1) != 0); uVar11 != 0; uVar11 = uVar11 - 1) {
      pcVar5 = pcVar16;
      pcVar16 = pcVar16 + 1;
      pcVar3 = pcVar20;
      pcVar20 = pcVar20 + 1;
      *pcVar5 = *pcVar3;
    }
    pcVar20 = local_b6;
    uVar11 = 0xffff;
    do {
      if (uVar11 == 0) break;
      uVar11 = uVar11 - 1;
      pcVar3 = pcVar20;
      pcVar20 = pcVar20 + 1;
    } while (*pcVar3 != '\0');
    ppppuVar14 = (undefined2 ****)((int)&local_b8 + ~uVar11);
    local_6 = ppppuVar14;
    ppppuVar14 = local_6;
    if (local_b6 <= ppppuVar14) {
      do {
        if ((*(char *)ppppuVar14 == '.') || (*(char *)ppppuVar14 == '\\')) break;
        ppppuVar14 = (undefined2 ****)((int)ppppuVar14 + -1);
      } while (local_b6 <= ppppuVar14);
    }
    if (*(char *)ppppuVar14 == '.') {
      uVar11 = 0xffff;
      pcVar20 = DAT_10f8_0840;
      do {
        if (uVar11 == 0) break;
        uVar11 = uVar11 - 1;
        pcVar3 = pcVar20;
        pcVar20 = pcVar20 + 1;
      } while (*pcVar3 != '\0');
      uVar11 = ~uVar11;
      piVar15 = (int *)(pcVar20 + -uVar11);
    }
    else {
      pcVar16 = local_b6;
      uVar11 = 0xffff;
      pcVar20 = DAT_10f8_0840;
      do {
        if (uVar11 == 0) break;
        uVar11 = uVar11 - 1;
        pcVar3 = pcVar20;
        pcVar20 = pcVar20 + 1;
      } while (*pcVar3 != '\0');
      uVar11 = ~uVar11;
      piVar15 = (int *)(pcVar20 + -uVar11);
      iVar8 = -1;
      do {
        if (iVar8 == 0) break;
        iVar8 = iVar8 + -1;
        pcVar3 = pcVar16;
        pcVar16 = pcVar16 + 1;
      } while (*pcVar3 != '\0');
      ppppuVar14 = (undefined2 ****)(pcVar16 + -1);
    }
    for (uVar12 = uVar11 >> 1; uVar12 != 0; uVar12 = uVar12 - 1) {
      ppppuVar4 = ppppuVar14;
      ppppuVar14 = ppppuVar14 + 1;
      piVar1 = piVar15;
      piVar15 = piVar15 + 1;
      *ppppuVar4 = (undefined2 ***)*piVar1;
    }
    for (uVar11 = (uint)((uVar11 & 1) != 0); uVar11 != 0; uVar11 = uVar11 - 1) {
      ppppuVar4 = ppppuVar14;
      ppppuVar14 = (undefined2 ****)((int)ppppuVar14 + 1);
      piVar1 = piVar15;
      piVar15 = (int *)((int)piVar15 + 1);
      *(char *)ppppuVar4 = (char)*piVar1;
    }
    FUN_1010_09dc(0x1010,local_b6);
    iVar8 = FUN_1010_09b0(0x1010,param_1,local_b6);
    if (iVar8 != 0) goto LAB_10b0_0b74;
  }
  local_1e = 0x213;
  uVar21 = 0x1010;
  local_1c = FUN_1010_01e0(param_1,0x83d);
  if (local_1c != 0) {
    FUN_1010_0724(local_1c,0,0,0x1000);
    SHOWCURSOR(0x1010,1);
    SETCURSOR(0x2cf0,DAT_10f8_3d76);
    puVar17 = &local_192;
    for (iVar8 = 0x80; iVar8 != 0; iVar8 = iVar8 + -1) {
      puVar2 = puVar17;
      puVar17 = (undefined2 *)((int)puVar17 + 1);
      *(undefined1 *)puVar2 = 0;
    }
    local_192 = 0x7776;
    local_190 = 1;
    local_18f = 1;
    local_18e = 0;
    local_18d = 0x43;
    local_18a = 0x80;
    local_188 = 0;
    local_1e = 0x2e3;
    uVar21 = 0x1010;
    iVar8 = FUN_1010_02ea(&local_192,0x80,1,local_1c);
    if (iVar8 == 1) {
      uVar21 = 0x1010;
      iVar8 = FUN_1010_02ea((undefined2 *)&DAT_10f8_4ce8,0x80,1,local_1c);
      if (iVar8 == 1) {
        uVar21 = 0x1010;
        iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10f8_40ae,1,0x50,local_1c);
        if (iVar8 == 0x50) {
          uVar21 = 0x1010;
          iVar8 = FUN_1010_02ea((undefined2 *)&DAT_10f8_4918,2,0x20,local_1c);
          if (iVar8 == 0x20) {
            uVar21 = 0x1010;
            iVar8 = FUN_1010_02ea(0x90,6,1,local_1c);
            if (iVar8 == 1) {
              uVar21 = 0x1010;
              iVar8 = FUN_1010_02ea((undefined2 *)&DAT_10f8_4d70,6,4,local_1c);
              if (iVar8 == 4) {
                uVar21 = 0x1010;
                iVar8 = FUN_1010_02ea(0x63a,0xc,0x28,local_1c);
                if (iVar8 == 0x28) {
                  uVar21 = 0x1010;
                  iVar8 = FUN_1010_02ea(0x81c,2,10,local_1c);
                  if (iVar8 == 10) {
                    uVar21 = 0x1010;
                    iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10f8_418e,1,0x50,local_1c);
                    if (iVar8 == 0x50) {
                      uVar23 = FUN_10b0_1724(local_1c,DAT_10f8_4dea);
                      uVar13 = (undefined2)((ulong)uVar23 >> 0x10);
                      if ((int)uVar23 != 0) {
                        uVar21 = 0x1010;
                        iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10f8_4100,3,1,local_1c);
                        if (iVar8 == 1) {
                          uVar21 = 0x1010;
                          iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10f8_3d7c,5,1,local_1c);
                          if (iVar8 == 1) {
                            uVar21 = 0x1010;
                            iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10f8_3d81,1,1,local_1c);
                            if (iVar8 == 1) {
                              uVar21 = 0x1010;
                              iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10f8_3d6c,6,1,local_1c);
                              if (iVar8 == 1) {
                                local_186 = FUN_1010_05a4(local_1c);
                                puVar17 = local_66;
                                for (iVar8 = 0x40; iVar8 != 0; iVar8 = iVar8 + -1) {
                                  puVar2 = puVar17;
                                  puVar17 = (undefined2 *)((int)puVar17 + 1);
                                  *(undefined1 *)puVar2 = 0;
                                }
                                local_66[0] = _DAT_10f8_4eb6;
                                local_62 = _DAT_10f8_4c52;
                                uStack_60 = _DAT_10f8_4c54;
                                uStack_5e = _DAT_10f8_4c56;
                                uStack_5c = DAT_10f8_4c58;
                                local_5b = DAT_10f8_3cfa;
                                local_59 = DAT_10f8_3cfc;
                                local_57 = DAT_10f8_0096;
                                local_55 = DAT_10f8_032c;
                                local_53 = DAT_10f8_032a;
                                local_51 = DAT_10f8_0830;
                                local_4f = DAT_10f8_00b2;
                                local_4d = DAT_10f8_4c62;
                                local_4b = DAT_10f8_4c64;
                                local_49 = DAT_10f8_0480;
                                local_47 = DAT_10f8_0482;
                                local_45 = DAT_10f8_4c60;
                                uVar21 = 0x1010;
                                ppppuVar14 = DAT_10f8_4c64;
                                local_184 = uVar13;
                                iVar8 = FUN_1010_02ea(local_66,0x40,1,local_1c);
                                if (iVar8 == 1) {
                                  local_182 = FUN_1010_05a4(local_1c);
                                  uVar21 = 0x1010;
                                  local_180 = ppppuVar14;
                                  iVar8 = FUN_1010_02ea((undefined2 *)&DAT_10f8_4e1e,10,1,local_1c);
                                  if (iVar8 == 1) {
                                    uVar21 = 0x1010;
                                    iVar8 = FUN_1010_02ea((undefined2 *)&DAT_10f8_4ce6,2,1,local_1c)
                                    ;
                                    if (iVar8 == 1) {
                                      if (DAT_10f8_4ce6 != (undefined2 *)0x0) {
                                        iVar8 = 0xe;
                                        if (1 < *(uint *)*DAT_10f8_4ce6) {
                                          iVar8 = *(int *)*DAT_10f8_4ce6 * 10 + 4;
                                        }
                                        uVar21 = 0x1010;
                                        iVar9 = FUN_1010_02ea((int *)*DAT_10f8_4ce6,1,iVar8,local_1c
                                                             );
                                        if (iVar9 != iVar8) goto LAB_10b0_0b48;
                                      }
                                      uVar21 = 0x1010;
                                      iVar8 = FUN_1010_02ea(&local_17,1,0x100,local_1c);
                                      if (iVar8 == 0x100) {
                                        local_17e = FUN_1010_05a4(local_1c);
                                        uVar21 = 0x1010;
                                        local_17c = ppppuVar14;
                                        iVar9 = FUN_1010_02ea(0x522,0xe,10,local_1c);
                                        iVar8 = local_1c;
                                        if (iVar9 == 10) {
                                          local_1a = 0;
                                          iVar9 = 0x522;
                                          do {
                                            if (*(int *)(iVar9 + 10) != 0) {
                                              uVar23 = FUN_10b0_184a(iVar8,*(undefined2 *)
                                                                            (iVar9 + 10));
                                              ppppuVar14 = (undefined2 ****)((ulong)uVar23 >> 0x10);
                                              if ((int)uVar23 == 0) goto LAB_10b0_0b48;
                                            }
                                            if (*(int *)(iVar9 + 0xc) != 0) {
                                              uVar23 = FUN_10b0_1724(iVar8,*(undefined2 *)
                                                                            (iVar9 + 0xc));
                                              ppppuVar14 = (undefined2 ****)((ulong)uVar23 >> 0x10);
                                              if ((int)uVar23 == 0) goto LAB_10b0_0b48;
                                            }
                                            iVar9 = iVar9 + 0xe;
                                            local_1a = local_1a + 1;
                                          } while (local_1a < 10);
                                          uVar21 = 0x1010;
                                          local_17a = FUN_1010_05a4(iVar8);
                                          local_258 = DAT_10f8_4cbc;
                                          local_256 = DAT_10f8_4128;
                                          local_254 = DAT_10f8_412a;
                                          ppppuVar19 = local_252;
                                          local_14._2_2_ = 0;
                                          local_178 = ppppuVar14;
                                          local_e = ppppuVar19;
                                          if (0 < DAT_10f8_4cbc) {
                                            local_10 = (undefined2 ***)&DAT_10f8_4b6f;
                                            do {
                                              GETWINDOWRECT(uVar21,&local_26,unaff_SS);
                                              SCREENTOCLIENT(0x2cf0,&local_26,unaff_SS);
                                              uVar21 = 0x2cf0;
                                              SCREENTOCLIENT(0x2cf0,&local_22,unaff_SS);
                                              *ppppuVar19 = local_26;
                                              ppppuVar19[1] = local_24;
                                              ppppuVar19[2] =
                                                   (undefined2 ***)(local_22 - (int)local_26);
                                              ppppuVar19[3] =
                                                   (undefined2 ***)(local_20 - (int)local_24);
                                              local_1a = 7;
                                              ppppuVar19[0xb] = (undefined2 ***)0xffff;
                                              ppppuVar14 = extraout_DX;
                                              if ((((uint)local_10[-2] & 1) == 0) &&
                                                 (ppppuVar14 = (undefined2 ****)*local_10,
                                                 ppppuVar14 != DAT_10f8_4dea)) {
                                                local_c = ppppuVar19 + 0xb;
                                                ppppuVar18 = ppppuVar14;
                                                local_8 = ppppuVar14;
                                                do {
                                                  local_a = (undefined2 ****)(*ppppuVar18)[5];
                                                  ppppuVar14 = (undefined2 ****)0x0;
                                                  ppppuVar6 = (undefined2 ****)
                                                              *(undefined2 *)((int)*local_a + 0x2b);
                                                  pppuVar7 = *local_a + 0x14;
                                                  while (ppppuVar6 != ppppuVar18) {
                                                    ppppuVar14 = (undefined2 ****)
                                                                 ((int)ppppuVar14 + 1);
                                                    ppppuVar6 = (undefined2 ****)pppuVar7[4];
                                                    pppuVar7 = (undefined2 ***)((int)pppuVar7 + 5);
                                                    local_8 = ppppuVar18;
                                                  }
                                                  local_1a = local_1a + -1;
                                                  local_c = local_c + -1;
                                                  *local_c = ppppuVar14;
                                                  ppppuVar18 = local_a;
                                                  local_e = ppppuVar19;
                                                  local_6 = ppppuVar14;
                                                } while (local_a != DAT_10f8_4dea);
                                              }
                                              if (local_1a != 0) {
                                                uVar21 = 0x1010;
                                                FUN_1010_0932(ppppuVar19 + 4,
                                                              ppppuVar19 + local_1a + 4,
                                                              (8 - local_1a) * 2);
                                              }
                                              local_10 = (undefined2 ***)((int)local_10 + 0x11);
                                              ppppuVar19 = ppppuVar19 + 0xc;
                                              local_14._2_2_ = local_14._2_2_ + 1;
                                              iVar8 = local_1c;
                                            } while (local_14._2_2_ < DAT_10f8_4cbc);
                                          }
                                          uVar21 = 0x1010;
                                          iVar9 = FUN_1010_02ea(&local_258,0xc6,1,iVar8);
                                          if (iVar9 == 1) {
                                            uVar21 = 0x1010;
                                            local_176 = FUN_1010_05a4(iVar8);
                                            local_174 = ppppuVar14;
                                            iVar9 = FUN_10b0_1c8e();
                                            if (iVar9 == 0) {
                                              iVar9 = FUN_10b0_24c2();
                                              if (iVar9 == 0) goto LAB_10b0_0b48;
                                            }
                                            uVar21 = 0x1010;
                                            iVar9 = FUN_1010_02ea(local_112,4,0x17,iVar8);
                                            if (iVar9 == 0x17) {
                                              uVar21 = 0x1010;
                                              iVar9 = FUN_1010_02ea(0x3d86,0x24,0x16,iVar8);
                                              if (iVar9 == 0x16) {
                                                uVar21 = 0x1010;
                                                iVar9 = FUN_1010_02ea(0x4e48,4,0x16,iVar8);
                                                if (iVar9 == 0x16) {
                                                  uVar21 = 0x1010;
                                                  local_10 = (undefined2 ***)FUN_1010_05a4(iVar8);
                                                  local_c = (undefined2 ****)&DAT_10f8_3d8c;
                                                  ppppuVar19 = local_112;
                                                  local_e = ppppuVar14;
                                                  local_6 = ppppuVar19;
                                                  uVar23 = CONCAT22(local_14._2_2_,
                                                                    (undefined2)local_14);
                                                  do {
                                                    pppuVar7 = *local_c;
                                                    local_14 = uVar23;
                                                    if (pppuVar7 == (undefined2 ***)0x0) {
                                                      if (local_c[1] == (undefined2 ***)0x0)
                                                      goto LAB_10b0_0922;
                                                      local_16 = FUN_10b0_2b68(local_c[1],local_1c);
                                                      if (local_16 == 0) goto LAB_10b0_0b48;
LAB_10b0_08ee:
                                                      ppppuVar14 = local_e;
                                                      *ppppuVar19 = local_10;
                                                      ppppuVar19[1] = ppppuVar14;
                                                      bVar22 = CARRY2((uint)local_10,local_16);
                                                      local_10 = (undefined2 ***)
                                                                 ((int)local_10 + local_16);
                                                      local_e = (undefined2 ****)
                                                                ((int)local_e + (uint)bVar22);
                                                    }
                                                    else {
                                                      lVar24 = GLOBALLOCK(uVar21,pppuVar7);
                                                      local_14._2_2_ = (int)((ulong)lVar24 >> 0x10);
                                                      uVar13 = (undefined2)lVar24;
                                                      uVar23 = 0;
                                                      uVar21 = 0x2cf0;
                                                      if (lVar24 != 0) {
                                                        pppuVar25 = pppuVar7;
                                                        local_14._0_2_ = uVar13;
                                                        local_16 = GLOBALSIZE(0x2cf0,pppuVar7,lVar24
                                                                             );
                                                        iVar8 = FUN_10b0_18b2(local_1c,local_16,
                                                                              pppuVar25,uVar13);
                                                        if (iVar8 != 0) {
                                                          uVar21 = 0x2cf0;
                                                          GLOBALUNLOCK(0x2cf0,pppuVar7);
                                                          goto LAB_10b0_08ee;
                                                        }
                                                        uVar21 = 0x2cf0;
                                                        GLOBALUNLOCK(0x2cf0,pppuVar7);
                                                        goto LAB_10b0_0b48;
                                                      }
LAB_10b0_0922:
                                                      local_14 = uVar23;
                                                      ppppuVar19[1] = (undefined2 ***)0x0;
                                                      *ppppuVar19 = (undefined2 ***)0x0;
                                                    }
                                                    iVar8 = local_1c;
                                                    local_c = local_c + 0x12;
                                                    ppppuVar19 = ppppuVar19 + 2;
                                                    uVar23 = local_14;
                                                  } while (ppppuVar19 < &local_ba);
                                                  local_ba = local_10;
                                                  local_b8 = local_e;
                                                  ppppuVar14 = local_e;
                                                  FUN_1010_0522(local_1c,local_176,local_174,0);
                                                  uVar21 = 0x1010;
                                                  iVar9 = FUN_1010_02ea(local_112,4,0x17,iVar8);
                                                  if (iVar9 == 0x17) {
                                                    FUN_1010_0522(iVar8,local_10,local_e,0);
                                                    local_172 = FUN_1010_05a4(iVar8);
                                                    uVar21 = 0x1010;
                                                    local_170 = ppppuVar14;
                                                    iVar9 = FUN_1010_02ea(0x504,2,1,iVar8);
                                                    if (iVar9 == 1) {
                                                      if (DAT_10f8_0504 != (undefined2 *)0x0) {
                                                        iVar9 = 0xe;
                                                        if (1 < *(uint *)*DAT_10f8_0504) {
                                                          iVar9 = *(int *)*DAT_10f8_0504 * 10 + 4;
                                                        }
                                                        uVar21 = 0x1010;
                                                        iVar10 = FUN_1010_02ea((int *)*DAT_10f8_0504
                                                                               ,1,iVar9,iVar8);
                                                        if (iVar10 != iVar9) goto LAB_10b0_0b48;
                                                      }
                                                      uVar21 = 0x1010;
                                                      iVar9 = FUN_1010_02ea(0x506,2,1,iVar8);
                                                      if (iVar9 == 1) {
                                                        if (DAT_10f8_0506 != (undefined2 *)0x0) {
                                                          iVar9 = 0xe;
                                                          if (1 < *(uint *)*DAT_10f8_0506) {
                                                            iVar9 = *(int *)*DAT_10f8_0506 * 10 + 4;
                                                          }
                                                          uVar21 = 0x1010;
                                                          iVar10 = FUN_1010_02ea((int *)*
                                                  DAT_10f8_0506,1,iVar9,iVar8);
                                                  if (iVar10 != iVar9) goto LAB_10b0_0b48;
                                                  }
                                                  FUN_1010_0522(iVar8,0,0,0);
                                                  uVar21 = 0x1010;
                                                  iVar9 = FUN_1010_02ea(&local_192,0x80,1,iVar8);
                                                  if (iVar9 == 1) {
                                                    FUN_1010_00bc(iVar8);
                                                    SETFOCUS(0x1010,DAT_10f8_4eae);
                                                    iVar8 = DAT_10f8_0096;
                                                    if (((undefined2 *)&DAT_10f8_3d8c)
                                                        [DAT_10f8_0096 * 0x12] != 0) {
                                                      GLOBALFREE(0x2cf0,((undefined2 *)
                                                                        &DAT_10f8_3d8c)
                                                                        [DAT_10f8_0096 * 0x12]);
                                                      iVar8 = DAT_10f8_0096;
                                                      ((undefined2 *)&DAT_10f8_3d8c)
                                                      [DAT_10f8_0096 * 0x12] = 0;
                                                    }
                                                    if (((undefined2 *)&DAT_10f8_3d8e)[iVar8 * 0x12]
                                                        != 0) {
                                                      FUN_10b0_2d28(((undefined2 *)&DAT_10f8_3d8e)
                                                                    [iVar8 * 0x12]);
                                                      ((undefined2 *)&DAT_10f8_3d8e)
                                                      [DAT_10f8_0096 * 0x12] = 0;
                                                    }
                                                    SETCURSOR(0x2cf0,DAT_10f8_3d72);
                                                    SHOWCURSOR(0x2cf0,0);
                                                    uVar11 = 0xffff;
                                                    do {
                                                      if (uVar11 == 0) break;
                                                      uVar11 = uVar11 - 1;
                                                      pcVar3 = param_1;
                                                      param_1 = param_1 + 1;
                                                    } while (*pcVar3 != '\0');
                                                    uVar11 = ~uVar11;
                                                    param_1 = param_1 + -uVar11;
                                                    pcVar20 = (char *)&DAT_10f8_48c2;
                                                    for (uVar12 = uVar11 >> 1; uVar12 != 0;
                                                        uVar12 = uVar12 - 1) {
                                                      pcVar5 = pcVar20;
                                                      pcVar20 = pcVar20 + 2;
                                                      pcVar3 = param_1;
                                                      param_1 = param_1 + 2;
                                                      *(undefined2 *)pcVar5 = *(undefined2 *)pcVar3;
                                                    }
                                                    for (uVar11 = (uint)((uVar11 & 1) != 0);
                                                        uVar11 != 0; uVar11 = uVar11 - 1) {
                                                      pcVar5 = pcVar20;
                                                      pcVar20 = pcVar20 + 1;
                                                      pcVar3 = param_1;
                                                      param_1 = param_1 + 1;
                                                      *pcVar5 = *pcVar3;
                                                    }
                                                    if (DAT_10f8_4c5a == 0) {
                                                      FUN_1010_09dc(0x2cf0,local_b6);
                                                    }
                                                    DAT_10f8_0834 = DAT_10f8_3cfa;
                                                    DAT_10f8_0836 = DAT_10f8_3cfc;
                                                    FUN_1048_0298(0,0x42e);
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
LAB_10b0_0b48:
  if (local_1c != 0) {
    FUN_1010_00bc(local_1c);
    uVar21 = 0x1010;
    FUN_1010_09dc(0x1010,param_1);
  }
  FUN_1010_09b0(uVar21,local_b6,param_1);
LAB_10b0_0b74:
  FUN_1060_0000(local_b6,local_1e);
  MESSAGEBOX(0x1060,0,0xb8,0x10f8,local_b6,unaff_SS);
  return 0;
}


