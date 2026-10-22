// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:0000; signature and types are provisional.
// Calls: [FUN_1040_11ac, FUN_1028_0464, FUN_1038_0bf6, FUN_1070_0c64, FUN_1040_10fa, FUN_1040_10b6, USER::SCROLLWINDOW, USER::UPDATEWINDOW, FUN_1020_0ad6, FUN_1038_0bac, FUN_1070_1afa, FUN_1088_122e, FUN_1088_135c, FUN_1070_1bbe, FUN_1070_01c6, FUN_1028_0804, USER::INVALIDATERECT, FUN_1028_03e2, FUN_1040_01c0, FUN_1028_127e, FUN_1088_17ac, FUN_1088_2290, FUN_1030_0298, FUN_1028_11d2, FUN_1040_0bb6]
// Callers: [FUN_1020_04a4]

/* WARNING: Type propagation algorithm not settling */

void __stdcall16far FUN_1028_0000(int param_1)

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
  
  iVar2 = DAT_10d8_4cee;
                    /* Segment:    6
                       Offset:     00015e00
                       Length:     188c
                       Min Alloc:  188c
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iVar3 = DAT_10d8_3d92;
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_a = (uint)DAT_10d8_4e22;
  local_8 = (uint)DAT_10d8_4e23;
  local_10 = 0;
  if (param_1 == 9) {
    iVar3 = (local_a * 0x40 + local_8) * 3;
    pcVar6 = (char *)(iVar3 + 0xcf2);
    if (*pcVar6 != '\x12') {
      uVar4 = 0x1cf;
LAB_1028_005a:
      FUN_1030_0298(0,uVar4);
      return;
    }
    if (*(char *)(iVar3 + 0xcf4) != '\0') {
      uVar4 = ((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar3 + 0xcf4)];
      iVar3 = *(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar3 + 0xcf4)];
joined_r0x10280083:
      local_6 = uVar4;
      if (iVar3 != 0) {
LAB_1028_01f9:
        if (DAT_10d8_023e != 0) {
          DAT_10d8_023e = 0;
          return;
        }
        local_6 = uVar4;
        if (DAT_10d8_0098 == 1) {
          FUN_1020_0ad6();
        }
        FUN_1028_127e(uVar4);
        uVar4 = FUN_1040_10b6(0x32,0);
        FUN_1040_0bb6(0,uVar4);
        if (pcVar6[2] == '\0') {
          return;
        }
        if (*(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[(byte)pcVar6[2]] != 0) {
          return;
        }
        iVar3 = FUN_1070_1afa(*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[(byte)pcVar6[2]]);
        if (iVar3 == 0) {
          return;
        }
        FUN_1070_01c6(pcVar6[2]);
        pcVar6[2] = '\0';
        return;
      }
    }
  }
  else {
    if (param_1 != 10) {
      uVar7 = 0x1040;
      FUN_1040_11ac(param_1,local_8,local_a,&local_e,&local_c);
      if (DAT_10d8_0388 == local_c) {
        DAT_10d8_023e = 0;
        if (DAT_10d8_0098 == 1) {
          uVar7 = 0x1020;
          FUN_1020_0ad6();
        }
        local_c = local_c + -1;
      }
      else if (local_c == -1) {
        if (DAT_10d8_0098 == 1) {
          uVar7 = 0x1020;
          FUN_1020_0ad6();
        }
        DAT_10d8_023e = 0;
        local_c = 0;
      }
      if (DAT_10d8_038a == local_e) {
        if (DAT_10d8_0098 == 1) {
          uVar7 = 0x1020;
          FUN_1020_0ad6();
        }
        DAT_10d8_023e = 0;
        local_e = local_e + -1;
      }
      else if (local_e == -1) {
        if (DAT_10d8_0098 == 1) {
          uVar7 = 0x1020;
          FUN_1020_0ad6();
        }
        DAT_10d8_023e = 0;
        local_e = 0;
      }
      iVar1 = (local_c * 0x40 + local_e) * 3;
      pcVar6 = (char *)(iVar1 + 0xcf2);
      if ((DAT_10d8_023e == 0) && (*pcVar6 == '\x10')) {
        *(uint *)pcVar6 = CONCAT11((char)((uint)*(undefined2 *)pcVar6 >> 8),0x11);
        uVar7 = 0x1088;
        FUN_1088_135c(1,local_e,local_c);
        local_10 = 0x32;
      }
      if ((*(char *)(iVar1 + 0xcf4) != '\0') &&
         (uVar4 = ((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar1 + 0xcf4)],
         *(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar1 + 0xcf4)] != 0))
      goto LAB_1028_01f9;
      iVar5 = FUN_1028_0804(pcVar6);
      if (iVar5 == 0) {
        DAT_10d8_023e = 0;
        return;
      }
      if (DAT_10d8_023e != 0) {
        uVar7 = 0x1088;
        iVar5 = FUN_1088_2290(*pcVar6);
        if ((iVar5 == 0xb) && ((*(byte *)(iVar1 + 0xcf3) & 0x10) == 0)) {
          DAT_10d8_023e = 0;
          return;
        }
        if (((DAT_10d8_0240 == 0) && ((*(byte *)(iVar1 + 0xcf3) & 0x20) != 0)) &&
           ((*(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf3) & 0x20) == 0)
           ) {
          DAT_10d8_023e = 0;
          return;
        }
        if ((DAT_10d8_00b2 != 0) && (iVar5 = FUN_1028_03e2(pcVar6), iVar5 != 0)) {
          DAT_10d8_023e = 0;
        }
      }
      local_10 = local_10 + 0x32;
      iVar5 = local_c;
      FUN_1028_0464(0,local_e,local_c);
      if ((*pcVar6 == '\r') && (DAT_10d8_4e40 == '\0')) {
        uVar7 = 0x1070;
        iVar5 = DAT_10d8_4fc6;
        FUN_1070_1bbe(1,0xc,DAT_10d8_4fc6);
        DAT_10d8_023e = 0;
      }
      if ((*(byte *)(iVar1 + 0xcf3) & 8) != 0) {
        FUN_1088_17ac(local_e,local_c);
        uVar7 = 0x32f0;
        iVar5 = DAT_10d8_4fc6;
        INVALIDATERECT(0x1088,DAT_10d8_023e,0,0,DAT_10d8_4fc6);
      }
      if (((DAT_10d8_4cee != iVar2) || (iVar3 != DAT_10d8_3d92)) &&
         (iVar5 = DAT_10d8_4fc6,
         SCROLLWINDOW(uVar7,0,0,0,0,(iVar2 - DAT_10d8_4cee) * 0x20,(iVar3 - DAT_10d8_3d92) * 0x20),
         DAT_10d8_0098 == 1)) {
        FUN_1040_01c0(local_e,local_c);
      }
      FUN_1088_122e(param_1);
      FUN_1028_11d2(10);
      if ((*(byte *)(iVar1 + 0xcf3) & 1) == 0) {
        if ((DAT_10d8_4cee != iVar2) || (iVar3 != DAT_10d8_3d92)) {
          UPDATEWINDOW(0x1088,DAT_10d8_4fc6,iVar5);
        }
      }
      else {
        FUN_1070_0c64();
      }
      goto LAB_1028_03b8;
    }
    iVar3 = (local_a * 0x40 + local_8) * 3;
    pcVar6 = (char *)(iVar3 + 0xcf2);
    if (*pcVar6 != '\x13') {
      uVar4 = 0x1d0;
      goto LAB_1028_005a;
    }
    if (*(char *)(iVar3 + 0xcf4) != '\0') {
      uVar4 = ((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar3 + 0xcf4)];
      iVar3 = *(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[*(byte *)(iVar3 + 0xcf4)];
      goto joined_r0x10280083;
    }
  }
  iVar3 = FUN_1038_0bac(local_8,local_a);
  iVar3 = (DAT_10d8_0096 * 9 + iVar3) * 4;
  FUN_1038_0bf6(*(undefined1 *)(iVar3 + 0x3da5),*(undefined1 *)(iVar3 + 0x3da4));
  local_10 = 0x32;
LAB_1028_03b8:
  uVar4 = FUN_1040_10fa(local_10,0);
  uVar4 = FUN_1040_10b6(uVar4,0);
  FUN_1040_0bb6(0,uVar4);
  return;
}


