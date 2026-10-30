// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:15b0; signature and types are provisional.
// Calls: [FUN_1020_0ad6, FUN_1078_5078, FUN_1078_4c26, FUN_1040_1176, FUN_1048_4fd4, FUN_1040_1626, FUN_1078_440c, FUN_1030_00ca, FUN_1078_5578, KERNEL::LOCALLOCK, FUN_1040_1266, FUN_1030_0e48, FUN_1040_031a, KERNEL::LOCALUNLOCK, FUN_1078_1142, FUN_1028_14c2, FUN_1040_113e, FUN_1088_135c, USER::UPDATEWINDOW, FUN_1030_0298, FUN_1088_1504]
// Callers: [FUN_1078_0ed4]

uint __stdcall16far
FUN_1078_15b0(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  uint *puVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  uint uVar5;
  int unaff_BP;
  int *piVar6;
  undefined2 uVar7;
  undefined1 *puVar8;
  undefined2 uVar9;
  undefined1 local_6c [80];
  uint local_1c [2];
  int local_18;
  uint local_16;
  uint local_14;
  int local_12;
  int local_10;
  int *local_e;
  uint local_c;
  int *local_a;
  uint local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar7 = 0x32f0;
  piVar6 = param_5;
  iVar2 = LOCALLOCK();
  local_10 = (uint)*(byte *)(iVar2 + 1) * 0x12 + 0xbd;
  uVar5 = (uint)*(byte *)(iVar2 + 0x16);
  local_8 = (uint)*(byte *)(iVar2 + 0x17);
  local_16 = 0;
  if (param_4 == 1) {
    local_a = (int *)FUN_1040_1176(local_8,uVar5,DAT_10d8_4e23,DAT_10d8_4e22);
    uVar7 = 0x1088;
    local_c = FUN_1088_1504(local_8,uVar5,DAT_10d8_4e23,DAT_10d8_4e22);
    if ((((*(uint *)(iVar2 + 10) & 0x201) == 0) &&
        (uVar7 = 0x1078, local_a < (int *)(uint)*(byte *)(local_10 + 4))) && (local_c != 0)) {
      uVar7 = 0x1040;
      iVar3 = FUN_1040_031a(2);
      if (iVar3 != 0) {
        *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) | 1;
      }
    }
    uVar4 = DAT_10d8_3d0c;
    if (((*(uint *)(iVar2 + 0x10) <= DAT_10d8_3d0c) &&
        ((*(uint *)(iVar2 + 0x10) < DAT_10d8_3d0c || (*(uint *)(iVar2 + 0xe) < DAT_10d8_3d0a)))) &&
       ((*(byte *)(iVar2 + 10) & 1) != 0)) {
      *(undefined1 *)(*param_5 + 0x1a) = 0;
      uVar7 = 0x1078;
      if ((local_a < (int *)(uint)*(byte *)(local_10 + 4)) && (local_c != 0)) {
        uVar7 = 0x1040;
        local_14 = uVar5;
        iVar3 = FUN_1040_1266(local_8,uVar5);
        if ((iVar3 != 0) || ((*(byte *)(iVar2 + 10) & 0x80) != 0)) {
          if (*(uint *)(iVar2 + 0x20) < 4) {
            if (*(int *)(iVar2 + 0x20) != 0) {
              uVar7 = 0x1040;
              iVar3 = FUN_1040_031a(4);
              if (iVar3 == 0) {
                local_1c[0] = (uint)(byte)(*(char *)(iVar2 + 0x1e) << 1) << 8 ^ local_1c[0] & 0x1ff
                              | 1;
                uVar7 = 0x1030;
                FUN_1030_0e48(1,1,local_1c,iVar2);
                DAT_10d8_023e = 0;
                if (DAT_10d8_0098 == 1) {
                  uVar7 = 0x1020;
                  FUN_1020_0ad6();
                }
                local_c = FUN_1078_5078(DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(iVar2 + 0x17),
                                        *(undefined1 *)(iVar2 + 0x16));
                if (*(byte *)(iVar2 + 0x15) != local_c) {
                  *(undefined1 *)(iVar2 + 0x15) = (undefined1)local_c;
                  uVar7 = 0x1040;
                  iVar3 = FUN_1040_1626(0,*(undefined1 *)(iVar2 + 0x17),
                                        *(undefined1 *)(iVar2 + 0x16),iVar2);
                  if (iVar3 != 0) {
                    uVar7 = 0x1088;
                    FUN_1088_135c(0,*(undefined1 *)(iVar2 + 0x17),*(undefined1 *)(iVar2 + 0x16));
                  }
                }
                uVar9 = 0x32f0;
                UPDATEWINDOW(uVar7,DAT_10d8_4fc6);
                FUN_1078_4c26(DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(iVar2 + 0x17),
                              *(undefined1 *)(iVar2 + 0x16),*(undefined2 *)(iVar2 + 0x1e));
                FUN_1078_440c(&local_18,local_1c,iVar2);
                if (local_18 != 0) {
                  uVar9 = 0x1030;
                  FUN_1030_0298(0,local_18);
                }
                if (DAT_10d8_4fd2 != 0) {
                  uVar7 = 0x32f0;
                  local_e = (int *)LOCALLOCK(uVar9,DAT_10d8_4fd2);
                  piVar6 = local_e + *local_e + 1;
                  local_a = piVar6;
                  if (local_e + 2 <= piVar6) {
                    do {
                      local_12 = iVar2;
                      iVar2 = *(int *)*piVar6;
                      iVar3 = *(int *)*piVar6;
                      uVar5 = FUN_1040_1176(local_8,local_14,*(undefined1 *)(iVar3 + 0x17),
                                            *(undefined1 *)(iVar3 + 0x16));
                      uVar7 = 0x1078;
                      if (uVar5 < *(byte *)(local_10 + 4)) {
                        uVar7 = 0x1088;
                        iVar3 = FUN_1088_1504(local_8,local_14,*(undefined1 *)(iVar2 + 0x17),
                                              *(undefined1 *)(iVar2 + 0x16));
                        if ((iVar3 != 0) &&
                           (uVar5 = FUN_1078_5078(*(undefined1 *)(iVar2 + 0x17),
                                                  *(undefined1 *)(iVar2 + 0x16),local_8,local_14),
                           uVar5 == local_c)) {
                          local_6 = ((undefined2 *)&DAT_10d8_4a66)
                                    [*(byte *)(((uint)*(byte *)(iVar2 + 0x16) * 0x40 +
                                               (uint)*(byte *)(iVar2 + 0x17)) * 3 + 0xcf4)];
                          puVar8 = local_6c;
                          uVar9 = 0x9f;
                          uVar7 = FUN_1078_5578(0,*(undefined1 *)(iVar2 + 1));
                          uVar7 = FUN_1048_4fd4(0,0,0,0,uVar7,uVar9,puVar8);
                          FUN_1030_00ca(0,uVar7);
                          uVar7 = 0x1028;
                          iVar2 = FUN_1028_14c2(0,0,local_1c[0] >> 9,*(undefined2 *)(local_12 + 2),
                                                local_6);
                          if (iVar2 != 0) {
                            local_16 = local_16 | 2;
                          }
                        }
                      }
                      piVar6 = piVar6 + -1;
                      iVar2 = local_12;
                    } while (local_e + 2 <= piVar6);
                  }
                  LOCALUNLOCK(uVar7,DAT_10d8_4fd2);
                }
                uVar7 = 0x1040;
                uVar4 = FUN_1040_113e(iVar2,0x32);
                puVar1 = (uint *)(iVar2 + 0xe);
                uVar5 = *puVar1;
                *puVar1 = *puVar1 + uVar4;
                *(int *)(iVar2 + 0x10) = *(int *)(iVar2 + 0x10) + (uint)CARRY2(uVar5,uVar4);
                *(int *)(iVar2 + 0x20) = *(int *)(iVar2 + 0x20) + -1;
                local_16 = local_16 | 1;
                DAT_10d8_4e2e = DAT_10d8_4e2e + -10;
              }
            }
          }
          else {
            *(int *)(iVar2 + 0x20) = *(int *)(iVar2 + 0x20) + -1;
          }
        }
      }
LAB_1078_18ce:
      LOCALUNLOCK(uVar7,param_5);
      if (local_16 != 0) {
        return local_16;
      }
      uVar5 = FUN_1078_1142(param_1,param_2,param_3,param_4,param_5);
      return uVar5;
    }
    *(uint *)(iVar2 + 0xe) = DAT_10d8_3d0a;
    *(uint *)(iVar2 + 0x10) = uVar4;
  }
  else {
    local_12 = iVar2;
    if (param_4 == 2) {
      puVar8 = local_6c;
      uVar9 = 0x1d;
      uVar7 = FUN_1078_5578(0,*(undefined1 *)(iVar2 + 1));
      uVar9 = FUN_1048_4fd4(0,0,0,0,uVar7,uVar9,puVar8);
      uVar7 = 0x1030;
      FUN_1030_00ca(0,uVar9);
    }
    else if (param_4 == 3) goto LAB_1078_18ce;
  }
  LOCALUNLOCK(uVar7,param_5,piVar6);
  return 0;
}


