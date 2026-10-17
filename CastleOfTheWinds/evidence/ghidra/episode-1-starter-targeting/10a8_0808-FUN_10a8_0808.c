// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:0808; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1090_30a4, FUN_10a0_1326, FUN_10a8_13fe, FUN_1048_0298, FUN_10a8_1602, FUN_1060_4d72, FUN_1090_3108, FUN_1058_1178, FUN_1088_0196, KERNEL::LOCALLOCK, FUN_1090_30e6, FUN_1058_11ae, FUN_1058_02d2, USER::SETCURSOR, FUN_1048_00ca, FUN_1040_149e, FUN_1088_1a2a, FUN_1090_07a4, FUN_1090_2710, FUN_1090_268a, FUN_1058_0314]
// Callers: [FUN_10a8_0332]

void __stdcall16far FUN_10a8_0808(int param_1,int param_2,int param_3)

{
  undefined2 *puVar1;
  int iVar2;
  undefined2 uVar3;
  uint uVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  int iVar7;
  int unaff_BP;
  char *pcVar8;
  undefined1 *puVar9;
  undefined2 uVar10;
  undefined1 local_116 [256];
  int local_16;
  int local_14;
  int local_12;
  undefined2 local_10;
  undefined2 local_e;
  int local_c;
  uint local_a;
  uint local_8;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  DAT_10f8_4eac = DAT_10f8_3d72;
  uVar3 = DAT_10f8_3d72;
  SETCURSOR();
  FUN_10a8_13fe(1,&param_1,&param_2);
  FUN_10a8_1602(param_3,param_1,param_2,DAT_10f8_4d1d,DAT_10f8_4d1c);
  uVar6 = local_10;
  switch(param_3) {
  case 0:
    local_c = 6;
    local_12 = 0;
    local_e = 0x13;
    uVar6 = 0x1fe;
    break;
  case 1:
    local_c = 8;
    local_12 = 0;
    uVar6 = 0x20a;
    goto LAB_10a8_0891;
  case 2:
    local_c = 10;
    local_12 = 0;
    uVar6 = 0x20b;
    goto LAB_10a8_08a5;
  case 3:
    local_c = 0xc;
    local_12 = 0;
    uVar6 = 0x20c;
    goto LAB_10a8_08e9;
  case 4:
    local_c = 0x10;
    local_12 = 8;
    uVar6 = 0x20d;
LAB_10a8_0891:
    local_e = 2;
    break;
  case 5:
    local_c = 0x12;
    local_12 = 9;
    uVar6 = 0x20e;
LAB_10a8_08a5:
    local_e = 4;
    break;
  case 6:
    local_c = 0x14;
    local_12 = 10;
    uVar6 = 0x20f;
LAB_10a8_08e9:
    local_e = 1;
  }
  iVar7 = (param_2 * 0x40 + param_1) * 3;
  pcVar8 = (char *)(iVar7 + 0xce2);
  local_a = (uint)*(byte *)(iVar7 + 0xce4);
  if ((local_a == 0) ||
     (local_6 = (undefined2 *)((undefined2 *)&DAT_10f8_4960)[local_a], *(int *)*local_6 == 0)) {
    if (*pcVar8 == '\x10') {
      if (param_3 != 0) {
        uVar3 = FUN_1060_4d72(0,0,0,0,uVar6,0x6f,local_116);
        FUN_1048_00ca(0,uVar3);
        *(uint *)pcVar8 =
             CONCAT11(*(undefined1 *)(iVar7 + 0xce3),
                      (-((*(byte *)(iVar7 + 0xce3) & 4) == 0) & 0xe5U) + 0x45);
        FUN_10a0_1326(0,param_1,param_2);
        goto LAB_10a8_0ade;
      }
      uVar3 = 0x70;
    }
    else if (*pcVar8 == '\0') {
      uVar3 = 0x25;
    }
    else {
      uVar3 = 0x26;
    }
    uVar3 = FUN_1060_4d72(0,0,0,0,uVar6,uVar3,local_116);
    FUN_1048_00ca(0,uVar3);
  }
  else {
    local_8 = FUN_1058_1178(param_1,param_2,DAT_10f8_4d1d,DAT_10f8_4d1c);
    iVar7 = LOCALLOCK(0x1058,*(undefined2 *)*local_6,uVar3);
    if (((int)local_8 < 6) || (iVar2 = FUN_1058_0314(100), (int)((local_8 - 5) * 5) <= iVar2)) {
      local_8 = (uint)((*(byte *)(iVar7 + 10) & 0x80) == 0);
      puVar9 = local_116;
      uVar10 = 0x24;
      uVar5 = uVar6;
      uVar3 = FUN_1090_30a4(0,*(undefined1 *)(iVar7 + 1));
    }
    else {
      if (local_12 == 0) {
        puVar9 = local_116;
        uVar10 = 0xd7;
        uVar3 = uVar6;
        uVar5 = FUN_1090_30a4(0,*(undefined1 *)(iVar7 + 1));
        uVar3 = FUN_1060_4d72(0,0,0,uVar5,uVar3,uVar10,puVar9);
        FUN_1048_00ca(0,uVar3);
        LOCALUNLOCK(0x1048,*(undefined2 *)*local_6);
        goto LAB_10a8_0ade;
      }
      local_c = local_12;
      puVar9 = local_116;
      uVar10 = 0xd6;
      uVar5 = FUN_1090_30a4(0,*(undefined1 *)(iVar7 + 1));
      uVar3 = uVar6;
    }
    uVar3 = FUN_1060_4d72(0,0,0,uVar3,uVar5,uVar10,puVar9);
    FUN_1048_00ca(0,uVar3);
    FUN_1090_3108(iVar7);
    if (local_8 != 0) {
      FUN_1090_07a4(0,0,0,3,*(undefined2 *)*local_6);
    }
    LOCALUNLOCK(0x1090,*(undefined2 *)*local_6);
    FUN_1040_149e(0,1,local_e,local_c,local_6);
  }
LAB_10a8_0ade:
  if (local_12 != 0) {
    local_c = 1;
    local_10 = uVar6;
    do {
      FUN_1058_11ae(local_c,param_1,param_2,&local_16,&local_14);
      uVar4 = (uint)*(byte *)((local_14 * 0x40 + local_16) * 3 + 0xce4);
      if ((uVar4 != 0) &&
         (puVar1 = (undefined2 *)((undefined2 *)&DAT_10f8_4960)[uVar4], *(int *)*puVar1 != 0)) {
        uVar10 = 0x24;
        uVar6 = *(undefined2 *)*puVar1;
        uVar3 = local_10;
        iVar7 = LOCALLOCK(0x1058,uVar6,local_10,0x24,local_116);
        uVar5 = FUN_1090_30a4(0,*(undefined1 *)(iVar7 + 1));
        uVar6 = FUN_1060_4d72(0,0,0,uVar5,uVar6,uVar3,uVar10);
        FUN_1048_00ca(0,uVar6);
        local_8 = (uint)((*(byte *)(iVar7 + 10) & 0x80) == 0);
        FUN_1090_3108(iVar7);
        if (local_8 != 0) {
          FUN_1090_07a4(0,0,0,3,*(undefined2 *)*puVar1);
        }
        LOCALUNLOCK(0x1090,*(undefined2 *)*puVar1);
        FUN_1040_149e(0,1,local_e,local_12,puVar1);
        if ((*(int *)*puVar1 == 0) && (iVar7 = FUN_1088_1a2a((int *)*puVar1), iVar7 != 0)) {
          FUN_1088_0196(uVar4);
          *(undefined1 *)((local_14 * 0x40 + local_16) * 3 + 0xce4) = 0;
        }
      }
      local_c = local_c + 1;
    } while (local_c < 9);
    iVar7 = FUN_1058_02d2(param_1,param_2);
    uVar6 = local_e;
    if (iVar7 != 0) {
      uVar3 = FUN_1060_4d72(0,0,0,0,local_10,0x2b,local_116);
      FUN_1048_00ca(0,uVar3);
      iVar7 = FUN_1090_2710(uVar6);
      if (iVar7 == 0) {
        local_6 = (undefined2 *)FUN_1090_30e6(uVar6);
        iVar7 = local_12;
        if ((local_6 != (undefined2 *)0xffff) &&
           (iVar2 = ((undefined2 *)&DAT_10f8_4918)[(int)local_6], iVar2 != 0)) {
          if (iVar2 < 1) {
            FUN_1048_0298(0,0x316);
            iVar7 = iVar7 << (-(byte)iVar2 & 0x1f);
          }
          else {
            FUN_1048_0298(0,0x159);
            iVar7 = iVar7 >> ((byte)iVar2 & 0x1f);
          }
        }
        FUN_1090_268a(0x210,iVar7);
      }
      else {
        FUN_1048_0298(0,0x159);
      }
    }
  }
  return;
}


