// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:224c; signature and types are provisional.
// Calls: [FUN_1068_07c2, KERNEL::LOCALLOCK, FUN_1068_00a8, FUN_1050_1f42, KERNEL::LOCALUNLOCK, FUN_1068_0066, FUN_1058_0a4a, FUN_1088_0000, FUN_1068_00f0, FUN_1068_0162, USER::SETRECT, FUN_1098_12a6]
// Callers: [FUN_1050_0a3a]

void __stdcall16far FUN_1050_224c(int *param_1,int *param_2)

{
  uint *puVar1;
  byte bVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  int *piVar6;
  int *piVar7;
  byte *pbVar8;
  int unaff_BP;
  uint *puVar9;
  undefined2 uVar10;
  undefined1 local_26 [8];
  uint *local_1e;
  uint local_1c;
  undefined2 local_1a;
  undefined2 local_18;
  undefined2 local_16;
  undefined2 local_14;
  undefined2 local_12;
  int local_10;
  int local_e;
  int local_c;
  int local_a;
  int *local_8;
  uint *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_1e = (uint *)*(int *)(DAT_10f8_0096 * 0x24 + 0x67);
  puVar9 = local_1e + 1;
  local_1a = *(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88);
  local_1c = 0;
  if (*local_1e != 0) {
    do {
      iVar3 = FUN_1050_1f42(*puVar9 != 0x17,&local_18,&local_16,&local_e,&local_c,*puVar9);
      if (iVar3 != 0) {
        if (((char)puVar9[1] != '\0') && ((char)puVar9[2] != -1)) {
          uVar10 = 0x1050;
          pbVar8 = (byte *)((((uint)(byte)puVar9[2] + local_c) * 0x40 +
                             (uint)*(byte *)((int)puVar9 + 5) + local_e) * 3 + 0xce4);
          uVar4 = (uint)*pbVar8;
          if (uVar4 == 0) {
            uVar10 = 0x1088;
            bVar2 = FUN_1088_0000(&local_10);
            *pbVar8 = bVar2;
          }
          else {
            local_10 = ((undefined2 *)&DAT_10f8_4960)[uVar4];
          }
          if (local_10 == 0) goto LAB_1050_231d;
          iVar3 = LOCALLOCK(uVar10,local_10);
          iVar5 = FUN_1068_00a8();
          *(int *)(iVar3 + 2) = iVar5;
          if (iVar5 != 0) {
            local_a = FUN_1068_07c2(puVar9[5],*(undefined1 *)((int)puVar9 + 3),(char)puVar9[1],
                                    local_1a);
            if (local_a != 0) {
              iVar5 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar3 + 2),local_a);
              if (iVar5 != 0) {
                LOCALUNLOCK(0x1068,local_10);
                goto LAB_1050_231d;
              }
LAB_1050_266c:
              FUN_1068_0066(local_a);
            }
LAB_1050_2674:
            FUN_1068_00f0(*(undefined2 *)(iVar3 + 2));
            *(undefined2 *)(iVar3 + 2) = 0;
          }
LAB_1050_2681:
          LOCALUNLOCK(0x1068,local_10);
          break;
        }
LAB_1050_231d:
        uVar10 = 0x1050;
        if ((char)puVar9[3] != '\0') {
          uVar10 = 0x1050;
          pbVar8 = (byte *)((((uint)(byte)puVar9[4] + local_c) * 0x40 +
                             (uint)*(byte *)((int)puVar9 + 9) + local_e) * 3 + 0xce4);
          uVar4 = (uint)*pbVar8;
          if (uVar4 == 0) {
            uVar10 = 0x1088;
            bVar2 = FUN_1088_0000(&local_10);
            *pbVar8 = bVar2;
          }
          else {
            local_10 = ((undefined2 *)&DAT_10f8_4960)[uVar4];
          }
          if (local_10 != 0) {
            iVar3 = LOCALLOCK(uVar10,local_10);
            iVar5 = FUN_1068_00a8();
            *(int *)(iVar3 + 2) = iVar5;
            if (iVar5 == 0) goto LAB_1050_2681;
            local_a = FUN_1068_07c2(puVar9[6],*(undefined1 *)((int)puVar9 + 7),(char)puVar9[3],
                                    local_1a);
            if (local_a == 0) goto LAB_1050_2674;
            iVar5 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar3 + 2),local_a);
            if (iVar5 == 0) goto LAB_1050_266c;
            uVar10 = 0x2cf0;
            LOCALUNLOCK(0x1068,local_10);
          }
        }
        SETRECT(uVar10,local_16,local_18,local_c,local_e,local_26);
        piVar6 = local_8;
        puVar1 = local_6;
        if ((char)puVar9[7] != '\0') {
          if ((char)puVar9[7] == '\x01') {
            local_8 = (int *)FUN_1098_12a6(2,(char)puVar9[8],*(undefined1 *)((int)puVar9 + 0xf),
                                           (uint)(byte)puVar9[9] + local_e,
                                           (uint)*(byte *)((int)puVar9 + 0x11) + local_c);
            *(byte *)(*local_8 + 0x1b) = *(byte *)(*local_8 + 0x1b) | 2;
            piVar6 = local_8;
            puVar1 = local_6;
            if ((((char)puVar9[1] != '\0') && ((char)puVar9[2] == -1)) &&
               (local_a = FUN_1068_07c2(puVar9[5],*(undefined1 *)((int)puVar9 + 3),(char)puVar9[1],
                                        local_1a), piVar6 = local_8, puVar1 = local_6, local_a != 0)
               ) {
              iVar3 = *(int *)(*local_8 + 8);
              if (iVar3 == 0) {
                iVar3 = FUN_1068_00a8();
                *(int *)(*local_8 + 8) = iVar3;
              }
              if (iVar3 == 0) {
                FUN_1068_0066(local_a);
              }
              iVar3 = FUN_1068_0162(0,0xffff,iVar3,local_a);
              piVar6 = local_8;
              puVar1 = local_6;
              if (iVar3 == 0) {
                FUN_1068_0066(local_a);
                piVar6 = local_8;
                puVar1 = local_6;
              }
            }
          }
          else {
            local_a = 0;
            piVar7 = (int *)((uint)(byte)puVar9[7] + DAT_10f8_4c60 + -1);
            local_8 = piVar7;
            local_6 = puVar9;
            for (; piVar7 != (int *)0x0; piVar7 = (int *)((int)piVar7 + -1)) {
              iVar3 = FUN_1058_0a4a(1,&local_14,&local_12,local_26);
              if (iVar3 != 0) {
                piVar6 = (int *)FUN_1098_12a6(2,(char)puVar9[8],*(undefined1 *)((int)puVar9 + 0xf),
                                              local_14,local_12);
                *(byte *)(*piVar6 + 0x1b) = *(byte *)(*piVar6 + 0x1b) | 2;
              }
              piVar6 = local_8;
              puVar1 = local_6;
            }
          }
        }
        local_6 = puVar1;
        local_8 = piVar6;
        piVar6 = local_8;
        puVar1 = local_6;
        if (*(char *)((int)puVar9 + 0x13) != '\0') {
          if (*(char *)((int)puVar9 + 0x13) == '\x01') {
            piVar6 = (int *)FUN_1098_12a6(2,*(undefined1 *)((int)puVar9 + 0x15),(char)puVar9[10],
                                          (uint)*(byte *)((int)puVar9 + 0x17) + local_e,
                                          (uint)(byte)puVar9[0xb] + local_c);
            *(byte *)(*piVar6 + 0x1b) = *(byte *)(*piVar6 + 0x1b) | 2;
            piVar6 = local_8;
            puVar1 = local_6;
          }
          else {
            local_a = 0;
            piVar7 = (int *)((uint)*(byte *)((int)puVar9 + 0x13) + DAT_10f8_4c60 + -1);
            local_8 = piVar7;
            local_6 = puVar9;
            for (; piVar7 != (int *)0x0; piVar7 = (int *)((int)piVar7 + -1)) {
              iVar3 = FUN_1058_0a4a(1,&local_14,&local_12,local_26);
              if (iVar3 != 0) {
                piVar6 = (int *)FUN_1098_12a6(2,*(undefined1 *)((int)puVar9 + 0x15),(char)puVar9[10]
                                              ,local_14,local_12);
                *(byte *)(*piVar6 + 0x1b) = *(byte *)(*piVar6 + 0x1b) | 2;
              }
              piVar6 = local_8;
              puVar1 = local_6;
            }
          }
        }
        local_6 = puVar1;
        local_8 = piVar6;
        if ((char)puVar9[0xc] != '\0') {
          iVar3 = ((uint)(byte)puVar9[0xc] + DAT_10f8_0096 * 9) * 4;
          *(char *)(iVar3 + 0x3d92) = *(char *)((int)puVar9 + 0x19) + (char)local_c;
          *(char *)(iVar3 + 0x3d93) = (char)puVar9[0xd] + (char)local_e;
        }
      }
      puVar9 = (uint *)((int)puVar9 + 0x1b);
      local_1c = local_1c + 1;
    } while (local_1c < *local_1e);
  }
  *param_2 = local_c;
  *param_1 = local_e;
  return;
}


