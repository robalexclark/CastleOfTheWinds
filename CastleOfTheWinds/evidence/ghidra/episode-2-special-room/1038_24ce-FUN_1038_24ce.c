// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:24ce; signature and types are provisional.
// Calls: [FUN_1070_0000, FUN_1040_0a50, FUN_1050_00f0, FUN_1050_00a8, FUN_1050_0066, FUN_1050_07c0, FUN_1038_21c4, KERNEL::LOCALLOCK, FUN_1050_0162, KERNEL::LOCALUNLOCK, USER::SETRECT, FUN_1080_1d06]
// Callers: [FUN_1038_0c6c]

void __stdcall16far FUN_1038_24ce(int *param_1,int *param_2)

{
  uint *puVar1;
  byte bVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  int *piVar6;
  byte *pbVar7;
  int unaff_BP;
  uint *puVar8;
  undefined2 uVar9;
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
  int local_8;
  uint *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_1e = (uint *)*(int *)(DAT_10d8_0096 * 0x24 + 0x9f);
  puVar8 = local_1e + 1;
  local_1a = *(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98);
  local_1c = 0;
  if (*local_1e != 0) {
    do {
      iVar3 = FUN_1038_21c4(*puVar8 != 0x17,&local_18,&local_16,&local_e,&local_c,*puVar8);
      if (iVar3 != 0) {
        if (((char)puVar8[1] != '\0') && ((char)puVar8[2] != -1)) {
          uVar9 = 0x1038;
          pbVar7 = (byte *)((((uint)(byte)puVar8[2] + local_c) * 0x40 +
                             (uint)*(byte *)((int)puVar8 + 5) + local_e) * 3 + 0xcf4);
          uVar4 = (uint)*pbVar7;
          if (uVar4 == 0) {
            uVar9 = 0x1070;
            bVar2 = FUN_1070_0000(&local_10);
            *pbVar7 = bVar2;
          }
          else {
            local_10 = ((undefined2 *)&DAT_10d8_4a66)[uVar4];
          }
          if (local_10 == 0) goto LAB_1038_259f;
          iVar3 = LOCALLOCK(uVar9,local_10);
          iVar5 = FUN_1050_00a8();
          *(int *)(iVar3 + 2) = iVar5;
          if (iVar5 != 0) {
            local_a = FUN_1050_07c0(puVar8[5],*(undefined1 *)((int)puVar8 + 3),(char)puVar8[1],
                                    local_1a);
            if (local_a != 0) {
              iVar5 = FUN_1050_0162(0,0xffff,*(undefined2 *)(iVar3 + 2),local_a);
              if (iVar5 != 0) {
                LOCALUNLOCK(0x1050,local_10);
                goto LAB_1038_259f;
              }
LAB_1038_290c:
              FUN_1050_0066(local_a);
            }
LAB_1038_2914:
            FUN_1050_00f0(*(undefined2 *)(iVar3 + 2));
            *(undefined2 *)(iVar3 + 2) = 0;
          }
LAB_1038_2921:
          LOCALUNLOCK(0x1050,local_10);
          break;
        }
LAB_1038_259f:
        uVar9 = 0x1038;
        if ((char)puVar8[3] != '\0') {
          uVar9 = 0x1038;
          pbVar7 = (byte *)((((uint)(byte)puVar8[4] + local_c) * 0x40 +
                             (uint)*(byte *)((int)puVar8 + 9) + local_e) * 3 + 0xcf4);
          uVar4 = (uint)*pbVar7;
          if (uVar4 == 0) {
            uVar9 = 0x1070;
            bVar2 = FUN_1070_0000(&local_10);
            *pbVar7 = bVar2;
          }
          else {
            local_10 = ((undefined2 *)&DAT_10d8_4a66)[uVar4];
          }
          if (local_10 != 0) {
            iVar3 = LOCALLOCK(uVar9,local_10);
            iVar5 = FUN_1050_00a8();
            *(int *)(iVar3 + 2) = iVar5;
            if (iVar5 == 0) goto LAB_1038_2921;
            local_a = FUN_1050_07c0(puVar8[6],*(undefined1 *)((int)puVar8 + 7),(char)puVar8[3],
                                    local_1a);
            if (local_a == 0) goto LAB_1038_2914;
            iVar5 = FUN_1050_0162(0,0xffff,*(undefined2 *)(iVar3 + 2),local_a);
            if (iVar5 == 0) goto LAB_1038_290c;
            uVar9 = 0x32f0;
            LOCALUNLOCK(0x1050,local_10);
          }
        }
        SETRECT(uVar9,local_16,local_18,local_c,local_e,local_26);
        iVar3 = local_8;
        puVar1 = local_6;
        if ((char)puVar8[7] != '\0') {
          if ((char)puVar8[7] == '\x01') {
            piVar6 = (int *)FUN_1080_1d06(2,(char)puVar8[8],*(undefined1 *)((int)puVar8 + 0xf),
                                          (uint)(byte)puVar8[9] + local_e,
                                          (uint)*(byte *)((int)puVar8 + 0x11) + local_c);
            *(byte *)(*piVar6 + 0x1b) = *(byte *)(*piVar6 + 0x1b) | 2;
            if ((((char)puVar8[1] != '\0') && ((char)puVar8[2] == -1)) &&
               (local_a = FUN_1050_07c0(puVar8[5],*(undefined1 *)((int)puVar8 + 3),(char)puVar8[1],
                                        local_1a), local_a != 0)) {
              local_8 = *(int *)(*piVar6 + 8);
              if (local_8 == 0) {
                local_8 = FUN_1050_00a8();
                *(int *)(*piVar6 + 8) = local_8;
              }
              if (local_8 == 0) {
                FUN_1050_0066(local_a);
              }
              iVar3 = FUN_1050_0162(0,0xffff,local_8,local_a);
              if (iVar3 == 0) {
                FUN_1050_0066(local_a);
              }
            }
            iVar3 = local_8;
            puVar1 = local_6;
            if ((((char)puVar8[8] == '\x0e') || ((char)puVar8[8] == '\x0f')) ||
               ((char)puVar8[8] == '\0')) {
              *(byte *)(*piVar6 + 0x1b) = *(byte *)(*piVar6 + 0x1b) | 1;
            }
          }
          else {
            local_a = 0;
            iVar5 = (uint)(byte)puVar8[7] + DAT_10d8_4d66 + -1;
            local_8 = iVar5;
            local_6 = puVar8;
            for (; iVar5 != 0; iVar5 = iVar5 + -1) {
              iVar3 = FUN_1040_0a50(1,&local_14,&local_12,local_26);
              if (iVar3 != 0) {
                piVar6 = (int *)FUN_1080_1d06(2,(char)puVar8[8],*(undefined1 *)((int)puVar8 + 0xf),
                                              local_14,local_12);
                *(byte *)(*piVar6 + 0x1b) = *(byte *)(*piVar6 + 0x1b) | 2;
              }
              iVar3 = local_8;
              puVar1 = local_6;
            }
          }
        }
        local_6 = puVar1;
        local_8 = iVar3;
        iVar3 = local_8;
        puVar1 = local_6;
        if (*(char *)((int)puVar8 + 0x13) != '\0') {
          if (*(char *)((int)puVar8 + 0x13) == '\x01') {
            piVar6 = (int *)FUN_1080_1d06(2,*(undefined1 *)((int)puVar8 + 0x15),(char)puVar8[10],
                                          (uint)*(byte *)((int)puVar8 + 0x17) + local_e,
                                          (uint)(byte)puVar8[0xb] + local_c);
            *(byte *)(*piVar6 + 0x1b) = *(byte *)(*piVar6 + 0x1b) | 2;
            iVar3 = local_8;
            puVar1 = local_6;
          }
          else {
            local_a = 0;
            iVar5 = (uint)*(byte *)((int)puVar8 + 0x13) + DAT_10d8_4d66 + -1;
            local_8 = iVar5;
            local_6 = puVar8;
            for (; iVar5 != 0; iVar5 = iVar5 + -1) {
              iVar3 = FUN_1040_0a50(1,&local_14,&local_12,local_26);
              if (iVar3 != 0) {
                piVar6 = (int *)FUN_1080_1d06(2,*(undefined1 *)((int)puVar8 + 0x15),(char)puVar8[10]
                                              ,local_14,local_12);
                *(byte *)(*piVar6 + 0x1b) = *(byte *)(*piVar6 + 0x1b) | 2;
              }
              iVar3 = local_8;
              puVar1 = local_6;
            }
          }
        }
        local_6 = puVar1;
        local_8 = iVar3;
        if ((char)puVar8[0xc] != '\0') {
          iVar3 = ((uint)(byte)puVar8[0xc] + DAT_10d8_0096 * 9) * 4;
          *(char *)(iVar3 + 0x3da2) = *(char *)((int)puVar8 + 0x19) + (char)local_c;
          *(char *)(iVar3 + 0x3da3) = (char)puVar8[0xd] + (char)local_e;
        }
      }
      puVar8 = (uint *)((int)puVar8 + 0x1b);
      local_1c = local_1c + 1;
    } while (local_1c < *local_1e);
  }
  *param_2 = local_c;
  *param_1 = local_e;
  return;
}


