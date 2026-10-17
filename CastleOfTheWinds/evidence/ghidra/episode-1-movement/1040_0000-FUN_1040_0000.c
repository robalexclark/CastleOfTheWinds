// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:0000; signature and types are provisional.
// Calls: [FUN_1088_1a2a, FUN_1050_09c4, FUN_1058_11ae, FUN_1058_0bb0, FUN_1088_0b70, FUN_1058_10fc, FUN_10a0_1326, FUN_1040_07e0, FUN_1088_0196, FUN_1058_01c2, FUN_10a0_11f8, FUN_1050_097a, FUN_10a0_2210, USER::UPDATEWINDOW, FUN_1040_125a, FUN_1058_10b8, USER::SCROLLWINDOW, FUN_1048_0298, FUN_1040_03c2, FUN_1040_11ae, FUN_1038_0ad6, FUN_1040_0444, FUN_10a0_1776, USER::INVALIDATERECT]
// Callers: [FUN_1038_04a4]

/* WARNING: Type propagation algorithm not settling */

void __stdcall16far FUN_1040_0000(int param_1)

{
  int iVar1;
  int iVar2;
  int iVar3;
  undefined2 uVar4;
  int iVar5;
  int unaff_BP;
  char *pcVar6;
  undefined2 uVar7;
  int local_10;
  int local_e;
  int local_c;
  uint local_a;
  uint local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iVar2 = DAT_10f8_4be8;
                    /* Segment:    9
                       Offset:     00019a50
                       Length:     1868
                       Min Alloc:  1868
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iVar3 = DAT_10f8_3d84;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_a = (uint)DAT_10f8_4d1c;
  local_8 = (uint)DAT_10f8_4d1d;
  local_10 = 0;
  if (param_1 == 9) {
    iVar3 = (local_a * 0x40 + local_8) * 3;
    pcVar6 = (char *)(iVar3 + 0xce2);
    if (*pcVar6 != '\x12') {
      uVar4 = 0x1cf;
LAB_1040_005a:
      FUN_1048_0298(0,uVar4);
      return;
    }
    if (*(char *)(iVar3 + 0xce4) != '\0') {
      uVar4 = ((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar3 + 0xce4)];
      iVar3 = *(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar3 + 0xce4)];
joined_r0x10400083:
      local_6 = uVar4;
      if (iVar3 != 0) {
LAB_1040_01f9:
        if (DAT_10f8_0330 != 0) {
          DAT_10f8_0330 = 0;
          return;
        }
        local_6 = uVar4;
        if (DAT_10f8_0098 == 1) {
          FUN_1038_0ad6();
        }
        FUN_1040_125a(uVar4);
        uVar4 = FUN_1058_10b8(0x32,0);
        FUN_1058_0bb0(0,uVar4);
        if (pcVar6[2] == '\0') {
          return;
        }
        if (*(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[(byte)pcVar6[2]] != 0) {
          return;
        }
        iVar3 = FUN_1088_1a2a(*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[(byte)pcVar6[2]]);
        if (iVar3 == 0) {
          return;
        }
        FUN_1088_0196(pcVar6[2]);
        pcVar6[2] = '\0';
        return;
      }
    }
  }
  else {
    if (param_1 != 10) {
      uVar7 = 0x1058;
      FUN_1058_11ae(param_1,local_8,local_a,&local_e,&local_c);
      if (DAT_10f8_0480 == local_c) {
        DAT_10f8_0330 = 0;
        if (DAT_10f8_0098 == 1) {
          uVar7 = 0x1038;
          FUN_1038_0ad6();
        }
        local_c = local_c + -1;
      }
      else if (local_c == -1) {
        if (DAT_10f8_0098 == 1) {
          uVar7 = 0x1038;
          FUN_1038_0ad6();
        }
        DAT_10f8_0330 = 0;
        local_c = 0;
      }
      if (DAT_10f8_0482 == local_e) {
        if (DAT_10f8_0098 == 1) {
          uVar7 = 0x1038;
          FUN_1038_0ad6();
        }
        DAT_10f8_0330 = 0;
        local_e = local_e + -1;
      }
      else if (local_e == -1) {
        if (DAT_10f8_0098 == 1) {
          uVar7 = 0x1038;
          FUN_1038_0ad6();
        }
        DAT_10f8_0330 = 0;
        local_e = 0;
      }
      iVar1 = (local_c * 0x40 + local_e) * 3;
      pcVar6 = (char *)(iVar1 + 0xce2);
      if ((DAT_10f8_0330 == 0) && (*pcVar6 == '\x10')) {
        *(uint *)pcVar6 = CONCAT11((char)((uint)*(undefined2 *)pcVar6 >> 8),0x11);
        uVar7 = 0x10a0;
        FUN_10a0_1326(1,local_e,local_c);
        local_10 = 0x32;
      }
      if ((*(char *)(iVar1 + 0xce4) != '\0') &&
         (uVar4 = ((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar1 + 0xce4)],
         *(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar1 + 0xce4)] != 0))
      goto LAB_1040_01f9;
      iVar5 = FUN_1040_07e0(pcVar6);
      if (iVar5 == 0) {
        DAT_10f8_0330 = 0;
        return;
      }
      if (DAT_10f8_0330 != 0) {
        uVar7 = 0x10a0;
        iVar5 = FUN_10a0_2210(*pcVar6);
        if ((iVar5 == 0xb) && ((*(byte *)(iVar1 + 0xce3) & 0x10) == 0)) {
          DAT_10f8_0330 = 0;
          return;
        }
        if (((DAT_10f8_0332 == 0) && ((*(byte *)(iVar1 + 0xce3) & 0x20) != 0)) &&
           ((*(byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce3) & 0x20) == 0)
           ) {
          DAT_10f8_0330 = 0;
          return;
        }
        if ((DAT_10f8_00b2 != 0) && (iVar5 = FUN_1040_03c2(pcVar6), iVar5 != 0)) {
          DAT_10f8_0330 = 0;
        }
      }
      local_10 = local_10 + 0x32;
      iVar5 = local_c;
      FUN_1040_0444(0,local_e,local_c);
      if ((*(byte *)(iVar1 + 0xce3) & 8) != 0) {
        FUN_10a0_1776(local_e,local_c);
        uVar7 = 0x2cf0;
        iVar5 = DAT_10f8_4eae;
        INVALIDATERECT(0x10a0,DAT_10f8_0330,0,0,DAT_10f8_4eae);
      }
      if (((DAT_10f8_4be8 != iVar2) || (DAT_10f8_3d84 != iVar3)) &&
         (iVar5 = DAT_10f8_4eae,
         SCROLLWINDOW(uVar7,0,0,0,0,(iVar2 - DAT_10f8_4be8) * 0x20,(iVar3 - DAT_10f8_3d84) * 0x20),
         DAT_10f8_0098 == 1)) {
        FUN_1058_01c2(local_e,local_c);
      }
      FUN_10a0_11f8(param_1);
      FUN_1040_11ae(10);
      if ((*(byte *)(iVar1 + 0xce3) & 1) == 0) {
        if ((DAT_10f8_4be8 != iVar2) || (DAT_10f8_3d84 != iVar3)) {
          UPDATEWINDOW(0x10a0,DAT_10f8_4eae,iVar5);
        }
      }
      else {
        FUN_1088_0b70();
      }
      goto LAB_1040_0397;
    }
    iVar3 = (local_a * 0x40 + local_8) * 3;
    pcVar6 = (char *)(iVar3 + 0xce2);
    if (*pcVar6 != '\x13') {
      uVar4 = 0x1d0;
      goto LAB_1040_005a;
    }
    if (*(char *)(iVar3 + 0xce4) != '\0') {
      uVar4 = ((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar3 + 0xce4)];
      iVar3 = *(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[*(byte *)(iVar3 + 0xce4)];
      goto joined_r0x10400083;
    }
  }
  iVar3 = FUN_1050_097a(local_8,local_a);
  iVar3 = (DAT_10f8_0096 * 9 + iVar3) * 4;
  FUN_1050_09c4(*(undefined1 *)(iVar3 + 0x3d95),*(undefined1 *)(iVar3 + 0x3d94));
  local_10 = 0x32;
LAB_1040_0397:
  uVar4 = FUN_1058_10fc(local_10,0);
  uVar4 = FUN_1058_10b8(uVar4,0);
  FUN_1058_0bb0(0,uVar4);
  return;
}


