// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:01fe; signature and types are provisional.
// Calls: [USER::MESSAGEBOX, KERNEL::GLOBALUNLOCK, FUN_1098_25c2, FUN_1010_00bc, FUN_1010_02ea, FUN_1010_097a, USER::SETCURSOR, FUN_1098_194a, FUN_1010_0724, FUN_1010_05a4, FUN_1010_0522, USER::GETWINDOWRECT, USER::SCREENTOCLIENT, FUN_1010_09dc, FUN_1010_0932, KERNEL::GLOBALFREE, FUN_1010_01e0, FUN_1098_1d8e, FUN_1010_09b0, FUN_1098_2e28, FUN_1098_2c68, USER::SETFOCUS, FUN_1048_0000, KERNEL::GLOBALLOCK, FUN_1098_1824, KERNEL::GLOBALSIZE, FUN_1030_0298, USER::SHOWCURSOR, FUN_1098_19b2]
// Callers: [FUN_1098_0000, FUN_1020_04a4]

/* WARNING: Type propagation algorithm not settling */
/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

undefined2 __stdcall16far FUN_1098_01fe(char *param_1)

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
  int local_270;
  undefined2 local_26e;
  undefined2 local_26c;
  undefined2 ***local_26a [96];
  undefined2 local_1aa;
  undefined1 local_1a8;
  undefined1 local_1a7;
  undefined1 local_1a6;
  undefined1 local_1a5;
  undefined2 local_1a2;
  undefined2 local_1a0;
  undefined2 local_19e;
  undefined2 local_19c;
  undefined2 local_19a;
  undefined2 ****local_198;
  undefined2 local_196;
  undefined2 ****local_194;
  undefined2 local_192;
  undefined2 ****local_190;
  undefined2 local_18e;
  undefined2 ****local_18c;
  undefined2 local_18a;
  undefined2 ****local_188;
  undefined2 ***local_12a [56];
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
  uStack_4 = 0x10d8;
  local_17 = 0xcc;
  local_1e = 0x32d;
  if (DAT_10d8_4fce != '\x01') {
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
      pcVar20 = DAT_10d8_075e;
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
      pcVar20 = DAT_10d8_075e;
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
    if (iVar8 != 0) goto LAB_1098_0b74;
  }
  local_1e = 0x213;
  uVar21 = 0x1010;
  local_1c = FUN_1010_01e0(param_1,0x75b);
  if (local_1c != 0) {
    FUN_1010_0724(local_1c,0,0,0x1000);
    SHOWCURSOR(0x1010,1);
    SETCURSOR(0x32f0,DAT_10d8_3d86);
    puVar17 = &local_1aa;
    for (iVar8 = 0x80; iVar8 != 0; iVar8 = iVar8 + -1) {
      puVar2 = puVar17;
      puVar17 = (undefined2 *)((int)puVar17 + 1);
      *(undefined1 *)puVar2 = 0;
    }
    local_1aa = 0x7777;
    local_1a8 = 1;
    local_1a7 = 1;
    local_1a6 = 0;
    local_1a5 = 0x43;
    local_1a2 = 0x80;
    local_1a0 = 0;
    local_1e = 0x2e3;
    uVar21 = 0x1010;
    iVar8 = FUN_1010_02ea(&local_1aa,0x80,1,local_1c);
    if (iVar8 == 1) {
      uVar21 = 0x1010;
      iVar8 = FUN_1010_02ea((undefined2 *)&DAT_10d8_4dee,0x80,1,local_1c);
      if (iVar8 == 1) {
        uVar21 = 0x1010;
        iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10d8_41a0,1,0x50,local_1c);
        if (iVar8 == 0x50) {
          uVar21 = 0x1010;
          iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10d8_4a1e,2,0x20,local_1c);
          if (iVar8 == 0x20) {
            uVar21 = 0x1010;
            iVar8 = FUN_1010_02ea(0x90,6,1,local_1c);
            if (iVar8 == 1) {
              uVar21 = 0x1010;
              iVar8 = FUN_1010_02ea((undefined2 *)&DAT_10d8_4e76,6,4,local_1c);
              if (iVar8 == 4) {
                uVar21 = 0x1010;
                iVar8 = FUN_1010_02ea(0x558,0xc,0x28,local_1c);
                if (iVar8 == 0x28) {
                  uVar21 = 0x1010;
                  iVar8 = FUN_1010_02ea(0x73a,2,10,local_1c);
                  if (iVar8 == 10) {
                    uVar21 = 0x1010;
                    iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10d8_4294,1,0x50,local_1c);
                    if (iVar8 == 0x50) {
                      uVar23 = FUN_1098_1824(local_1c,DAT_10d8_4ef0);
                      uVar13 = (undefined2)((ulong)uVar23 >> 0x10);
                      if ((int)uVar23 != 0) {
                        uVar21 = 0x1010;
                        iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10d8_41f2,3,1,local_1c);
                        if (iVar8 == 1) {
                          uVar21 = 0x1010;
                          iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10d8_3d8c,5,1,local_1c);
                          if (iVar8 == 1) {
                            uVar21 = 0x1010;
                            iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10d8_3d91,1,1,local_1c);
                            if (iVar8 == 1) {
                              uVar21 = 0x1010;
                              iVar8 = FUN_1010_02ea((undefined1 *)&DAT_10d8_3d7c,6,1,local_1c);
                              if (iVar8 == 1) {
                                local_19e = FUN_1010_05a4(local_1c);
                                puVar17 = local_66;
                                for (iVar8 = 0x40; iVar8 != 0; iVar8 = iVar8 + -1) {
                                  puVar2 = puVar17;
                                  puVar17 = (undefined2 *)((int)puVar17 + 1);
                                  *(undefined1 *)puVar2 = 0;
                                }
                                local_66[0] = _DAT_10d8_4fce;
                                local_62 = _DAT_10d8_4d58;
                                uStack_60 = _DAT_10d8_4d5a;
                                uStack_5e = _DAT_10d8_4d5c;
                                uStack_5c = DAT_10d8_4d5e;
                                local_5b = DAT_10d8_3d0a;
                                local_59 = DAT_10d8_3d0c;
                                local_57 = DAT_10d8_0096;
                                local_55 = DAT_10d8_023a;
                                local_53 = DAT_10d8_0238;
                                local_51 = DAT_10d8_074e;
                                local_4f = DAT_10d8_00b2;
                                local_4d = DAT_10d8_4d68;
                                local_4b = DAT_10d8_4d6a;
                                local_49 = DAT_10d8_0388;
                                local_47 = DAT_10d8_038a;
                                local_45 = DAT_10d8_4d66;
                                uVar21 = 0x1010;
                                ppppuVar14 = DAT_10d8_4d6a;
                                local_19c = uVar13;
                                iVar8 = FUN_1010_02ea(local_66,0x40,1,local_1c);
                                if (iVar8 == 1) {
                                  local_19a = FUN_1010_05a4(local_1c);
                                  uVar21 = 0x1010;
                                  local_198 = ppppuVar14;
                                  iVar8 = FUN_1010_02ea((undefined2 *)&DAT_10d8_4f1e,10,1,local_1c);
                                  if (iVar8 == 1) {
                                    uVar21 = 0x1010;
                                    iVar8 = FUN_1010_02ea((undefined2 *)&DAT_10d8_4dec,2,1,local_1c)
                                    ;
                                    if (iVar8 == 1) {
                                      if (DAT_10d8_4dec != (undefined2 *)0x0) {
                                        iVar8 = 0xe;
                                        if (1 < *(uint *)*DAT_10d8_4dec) {
                                          iVar8 = *(int *)*DAT_10d8_4dec * 10 + 4;
                                        }
                                        uVar21 = 0x1010;
                                        iVar9 = FUN_1010_02ea((int *)*DAT_10d8_4dec,1,iVar8,local_1c
                                                             );
                                        if (iVar9 != iVar8) goto LAB_1098_0b48;
                                      }
                                      uVar21 = 0x1010;
                                      iVar8 = FUN_1010_02ea(&local_17,1,0x100,local_1c);
                                      if (iVar8 == 0x100) {
                                        local_196 = FUN_1010_05a4(local_1c);
                                        uVar21 = 0x1010;
                                        local_194 = ppppuVar14;
                                        iVar9 = FUN_1010_02ea(0x42a,0xe,0xc,local_1c);
                                        iVar8 = local_1c;
                                        if (iVar9 == 0xc) {
                                          local_1a = 0;
                                          iVar9 = 0x42a;
                                          do {
                                            if (*(int *)(iVar9 + 10) != 0) {
                                              uVar23 = FUN_1098_194a(iVar8,*(undefined2 *)
                                                                            (iVar9 + 10));
                                              ppppuVar14 = (undefined2 ****)((ulong)uVar23 >> 0x10);
                                              if ((int)uVar23 == 0) goto LAB_1098_0b48;
                                            }
                                            if (*(int *)(iVar9 + 0xc) != 0) {
                                              uVar23 = FUN_1098_1824(iVar8,*(undefined2 *)
                                                                            (iVar9 + 0xc));
                                              ppppuVar14 = (undefined2 ****)((ulong)uVar23 >> 0x10);
                                              if ((int)uVar23 == 0) goto LAB_1098_0b48;
                                            }
                                            iVar9 = iVar9 + 0xe;
                                            local_1a = local_1a + 1;
                                          } while (local_1a < 0xc);
                                          uVar21 = 0x1010;
                                          local_192 = FUN_1010_05a4(iVar8);
                                          local_270 = DAT_10d8_4dc2;
                                          local_26e = DAT_10d8_422e;
                                          local_26c = DAT_10d8_4230;
                                          ppppuVar19 = local_26a;
                                          local_14._2_2_ = 0;
                                          local_190 = ppppuVar14;
                                          local_e = ppppuVar19;
                                          if (0 < DAT_10d8_4dc2) {
                                            local_10 = (undefined2 ***)&DAT_10d8_4c75;
                                            do {
                                              GETWINDOWRECT(uVar21,&local_26,unaff_SS);
                                              SCREENTOCLIENT(0x32f0,&local_26,unaff_SS);
                                              uVar21 = 0x32f0;
                                              SCREENTOCLIENT(0x32f0,&local_22,unaff_SS);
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
                                                 ppppuVar14 != DAT_10d8_4ef0)) {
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
                                                } while (local_a != DAT_10d8_4ef0);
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
                                            } while (local_14._2_2_ < DAT_10d8_4dc2);
                                          }
                                          uVar21 = 0x1010;
                                          iVar9 = FUN_1010_02ea(&local_270,0xc6,1,iVar8);
                                          if (iVar9 == 1) {
                                            uVar21 = 0x1010;
                                            local_18e = FUN_1010_05a4(iVar8);
                                            local_18c = ppppuVar14;
                                            iVar9 = FUN_1098_1d8e();
                                            if (iVar9 == 0) {
                                              iVar9 = FUN_1098_25c2();
                                              if (iVar9 == 0) goto LAB_1098_0b48;
                                            }
                                            uVar21 = 0x1010;
                                            iVar9 = FUN_1010_02ea(local_12a,4,0x1d,iVar8);
                                            if (iVar9 == 0x1d) {
                                              uVar21 = 0x1010;
                                              iVar9 = FUN_1010_02ea(0x3d96,0x24,0x1c,iVar8);
                                              if (iVar9 == 0x1c) {
                                                uVar21 = 0x1010;
                                                iVar9 = FUN_1010_02ea(0x4f48,4,0x1c,iVar8);
                                                if (iVar9 == 0x1c) {
                                                  uVar21 = 0x1010;
                                                  local_10 = (undefined2 ***)FUN_1010_05a4(iVar8);
                                                  local_c = (undefined2 ****)&DAT_10d8_3d9c;
                                                  ppppuVar19 = local_12a;
                                                  local_e = ppppuVar14;
                                                  local_6 = ppppuVar19;
                                                  uVar23 = CONCAT22(local_14._2_2_,
                                                                    (undefined2)local_14);
                                                  do {
                                                    pppuVar7 = *local_c;
                                                    local_14 = uVar23;
                                                    if (pppuVar7 == (undefined2 ***)0x0) {
                                                      if (local_c[1] == (undefined2 ***)0x0)
                                                      goto LAB_1098_0922;
                                                      local_16 = FUN_1098_2c68(local_c[1],local_1c);
                                                      if (local_16 == 0) goto LAB_1098_0b48;
LAB_1098_08ee:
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
                                                      uVar21 = 0x32f0;
                                                      if (lVar24 != 0) {
                                                        pppuVar25 = pppuVar7;
                                                        local_14._0_2_ = uVar13;
                                                        local_16 = GLOBALSIZE(0x32f0,pppuVar7,lVar24
                                                                             );
                                                        iVar8 = FUN_1098_19b2(local_1c,local_16,
                                                                              pppuVar25,uVar13);
                                                        if (iVar8 != 0) {
                                                          uVar21 = 0x32f0;
                                                          GLOBALUNLOCK(0x32f0,pppuVar7);
                                                          goto LAB_1098_08ee;
                                                        }
                                                        uVar21 = 0x32f0;
                                                        GLOBALUNLOCK(0x32f0,pppuVar7);
                                                        goto LAB_1098_0b48;
                                                      }
LAB_1098_0922:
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
                                                  FUN_1010_0522(local_1c,local_18e,local_18c,0);
                                                  uVar21 = 0x1010;
                                                  iVar9 = FUN_1010_02ea(local_12a,4,0x1d,iVar8);
                                                  if (iVar9 == 0x1d) {
                                                    FUN_1010_0522(iVar8,local_10,local_e,0);
                                                    local_18a = FUN_1010_05a4(iVar8);
                                                    uVar21 = 0x1010;
                                                    local_188 = ppppuVar14;
                                                    iVar9 = FUN_1010_02ea(0x40c,2,1,iVar8);
                                                    if (iVar9 == 1) {
                                                      if (DAT_10d8_040c != (undefined2 *)0x0) {
                                                        iVar9 = 0xe;
                                                        if (1 < *(uint *)*DAT_10d8_040c) {
                                                          iVar9 = *(int *)*DAT_10d8_040c * 10 + 4;
                                                        }
                                                        uVar21 = 0x1010;
                                                        iVar10 = FUN_1010_02ea((int *)*DAT_10d8_040c
                                                                               ,1,iVar9,iVar8);
                                                        if (iVar10 != iVar9) goto LAB_1098_0b48;
                                                      }
                                                      uVar21 = 0x1010;
                                                      iVar9 = FUN_1010_02ea(0x40e,2,1,iVar8);
                                                      if (iVar9 == 1) {
                                                        if (DAT_10d8_040e != (undefined2 *)0x0) {
                                                          iVar9 = 0xe;
                                                          if (1 < *(uint *)*DAT_10d8_040e) {
                                                            iVar9 = *(int *)*DAT_10d8_040e * 10 + 4;
                                                          }
                                                          uVar21 = 0x1010;
                                                          iVar10 = FUN_1010_02ea((int *)*
                                                  DAT_10d8_040e,1,iVar9,iVar8);
                                                  if (iVar10 != iVar9) goto LAB_1098_0b48;
                                                  }
                                                  FUN_1010_0522(iVar8,0,0,0);
                                                  uVar21 = 0x1010;
                                                  iVar9 = FUN_1010_02ea(&local_1aa,0x80,1,iVar8);
                                                  if (iVar9 == 1) {
                                                    FUN_1010_00bc(iVar8);
                                                    SETFOCUS(0x1010,DAT_10d8_4fc6);
                                                    iVar8 = DAT_10d8_0096;
                                                    if (((undefined2 *)&DAT_10d8_3d9c)
                                                        [DAT_10d8_0096 * 0x12] != 0) {
                                                      GLOBALFREE(0x32f0,((undefined2 *)
                                                                        &DAT_10d8_3d9c)
                                                                        [DAT_10d8_0096 * 0x12]);
                                                      iVar8 = DAT_10d8_0096;
                                                      ((undefined2 *)&DAT_10d8_3d9c)
                                                      [DAT_10d8_0096 * 0x12] = 0;
                                                    }
                                                    if (((undefined2 *)&DAT_10d8_3d9e)[iVar8 * 0x12]
                                                        != 0) {
                                                      FUN_1098_2e28(((undefined2 *)&DAT_10d8_3d9e)
                                                                    [iVar8 * 0x12]);
                                                      ((undefined2 *)&DAT_10d8_3d9e)
                                                      [DAT_10d8_0096 * 0x12] = 0;
                                                    }
                                                    SETCURSOR(0x32f0,DAT_10d8_3d82);
                                                    SHOWCURSOR(0x32f0,0);
                                                    uVar11 = 0xffff;
                                                    do {
                                                      if (uVar11 == 0) break;
                                                      uVar11 = uVar11 - 1;
                                                      pcVar3 = param_1;
                                                      param_1 = param_1 + 1;
                                                    } while (*pcVar3 != '\0');
                                                    uVar11 = ~uVar11;
                                                    param_1 = param_1 + -uVar11;
                                                    pcVar20 = (char *)&DAT_10d8_49c8;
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
                                                    if (DAT_10d8_4d60 == 0) {
                                                      FUN_1010_09dc(0x32f0,local_b6);
                                                    }
                                                    DAT_10d8_0752 = DAT_10d8_3d0a;
                                                    DAT_10d8_0754 = DAT_10d8_3d0c;
                                                    FUN_1030_0298(0,0x42e);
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
LAB_1098_0b48:
  if (local_1c != 0) {
    FUN_1010_00bc(local_1c);
    uVar21 = 0x1010;
    FUN_1010_09dc(0x1010,param_1);
  }
  FUN_1010_09b0(uVar21,local_b6,param_1);
LAB_1098_0b74:
  FUN_1048_0000(local_b6,local_1e);
  MESSAGEBOX(0x1048,0,0xb8,0x10d8,local_b6,unaff_SS);
  return 0;
}


