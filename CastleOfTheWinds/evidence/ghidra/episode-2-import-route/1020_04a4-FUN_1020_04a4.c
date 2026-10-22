// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1020:04a4; signature and types are provisional.
// Calls: [FUN_1090_00e4, FUN_1028_113a, FUN_1028_0d36, FUN_1020_0f62, FUN_1028_0850, FUN_1030_063c, FUN_1020_0af6, USER::MESSAGEBEEP, FUN_1098_0000, FUN_1028_09f8, FUN_1090_0332, FUN_1028_0fc4, FUN_1040_00e8, FUN_1028_0b12, FUN_1000_1e7a, FUN_1020_0e2e, FUN_1028_16aa, FUN_1098_01fe, FUN_1028_0ed6, FUN_1028_0f9c, FUN_1040_0bb6, FUN_1028_0000, FUN_1040_0066, USER::RELEASECAPTURE, FUN_1028_08b2, USER::SETCURSOR, FUN_1040_0ff4, FUN_1028_0996, FUN_1030_0298, FUN_1008_0d4c, FUN_10c8_0df2, FUN_1020_10ce, FUN_1030_05f2, FUN_1028_0c16]
// Callers: [TOOLBARWNDPROC, INVENTORYWNDPROC, FUN_1020_081e, ZOOMWNDPROC, WNDPROC, DUNGEONWNDPROC]

void __stdcall16far FUN_1020_04a4(int param_1)

{
  undefined2 uVar1;
  uint uVar2;
  int iVar3;
  int unaff_BP;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar1 = DAT_10d8_023c;
  do {
    if (param_1 == 0) {
      DAT_10d8_023c = uVar1;
      return;
    }
    DAT_10d8_023c = uVar1;
    switch(param_1) {
    case 1:
    case 2:
    case 3:
    case 4:
    case 5:
    case 6:
    case 7:
    case 8:
    case 9:
    case 10:
    case 0x2b:
    case 0x2c:
    case 0x2d:
    case 0x2e:
    case 0x2f:
    case 0x30:
    case 0x31:
    case 0x32:
      FUN_1028_0000(param_1);
      break;
    case 0xb:
      iVar3 = FUN_1040_0066(&local_8,&local_6);
      if (iVar3 == 0) {
LAB_1020_059a:
        MESSAGEBEEP(0x1040,0);
      }
      else {
        FUN_1028_08b2(local_8,local_6);
      }
      break;
    case 0xc:
      FUN_1028_0850();
      break;
    case 0xd:
    case 0xe:
    case 0xf:
    case 0x10:
    case 0x11:
    case 0x12:
    case 0x13:
    case 0x14:
    case 0x1b:
      FUN_1028_0ed6(param_1);
      break;
    case 0x15:
      FUN_1030_0298(0,0x207);
      DAT_10d8_4fc4 = DAT_10d8_3d82;
      SETCURSOR(0x1030,DAT_10d8_3d82);
      DAT_10d8_0238 = 0;
      DAT_10d8_074e = 0xffff;
      if (DAT_10d8_0098 != 0) {
        RELEASECAPTURE(0x32f0);
        DAT_10d8_0098 = 0;
      }
      break;
    case 0x16:
      iVar3 = FUN_1040_0066(&local_8,&local_6);
      if (iVar3 == 0) goto LAB_1020_059a;
      FUN_1028_09f8(local_8,local_6);
      break;
    case 0x17:
      FUN_1028_0996();
      break;
    case 0x18:
      iVar3 = FUN_1040_0066(&local_8,&local_6);
      if (iVar3 == 0) goto LAB_1020_059a;
      FUN_1028_0b12(local_8,local_6);
      break;
    case 0x19:
      FUN_1030_05f2();
      break;
    case 0x1a:
      iVar3 = FUN_1040_0066(&local_8,&local_6);
      if (iVar3 == 0) goto LAB_1020_059a;
      FUN_1030_063c(local_8,local_6);
      break;
    case 0x1c:
      FUN_1020_0af6();
      break;
    case 0x1d:
      FUN_1028_0f9c();
      break;
    case 0x1e:
    case 0x1f:
    case 0x20:
    case 0x21:
    case 0x22:
    case 0x23:
    case 0x24:
    case 0x25:
    case 0x26:
      FUN_1028_0fc4(param_1);
      break;
    case 0x27:
      FUN_1028_113a();
      break;
    case 0x28:
      FUN_1040_0bb6(1,0x32);
      break;
    case 0x29:
      FUN_1090_0332();
      break;
    case 0x2a:
      FUN_1028_16aa();
      break;
    case 0x33:
      if ((DAT_10d8_4e8e != 0) || (iVar3 = FUN_1008_0d4c(0), iVar3 != 0)) {
        FUN_10c8_0df2();
        uVar1 = 2;
        goto LAB_1020_06c8;
      }
      break;
    case 0x35:
      iVar3 = FUN_1040_0066(&local_8,&local_6);
      if (iVar3 == 0) goto LAB_1020_059a;
      FUN_1028_0d36(local_8,local_6);
      break;
    case 0x36:
      FUN_1028_0c16();
      break;
    case 0x37:
      uVar1 = 3;
      goto LAB_1020_06c8;
    case 0x39:
      DAT_10d8_023c = 0;
      DAT_10d8_4a4a = 1;
      FUN_1040_0bb6(0,uVar1);
      DAT_10d8_4a4a = 0;
      break;
    case 0x3a:
      FUN_1020_0e2e();
      break;
    case 0x3b:
      FUN_1020_0f62();
      break;
    case 0x3c:
      FUN_1040_00e8(&local_8,&local_6);
      uVar2 = DAT_10d8_4e6e >> 1;
      if (local_6 < uVar2) {
        DAT_10d8_4de8 = 0;
      }
      else if (DAT_10d8_0388 < uVar2 + local_6) {
        DAT_10d8_4de8 = DAT_10d8_0388 - DAT_10d8_4e6e;
      }
      else {
        DAT_10d8_4de8 = local_6 - uVar2;
      }
      uVar2 = DAT_10d8_4a64 >> 1;
      if (local_8 < uVar2) {
        DAT_10d8_4a60 = 0;
      }
      else if (DAT_10d8_038a < uVar2 + local_8) {
        DAT_10d8_4a60 = DAT_10d8_038a - DAT_10d8_4a64;
      }
      else {
        DAT_10d8_4a60 = local_8 - uVar2;
      }
    case 0x34:
    case 0x38:
      uVar1 = 1;
LAB_1020_06c8:
      FUN_1000_1e7a(uVar1);
      break;
    case 0x3d:
      if (DAT_10d8_49c8 == '\0') goto switchD_1020_04cb_caseD_3e;
      FUN_1098_01fe((undefined1 *)&DAT_10d8_49c8);
      break;
    case 0x3e:
switchD_1020_04cb_caseD_3e:
      FUN_1098_0000();
      break;
    case 0x46:
    case 0x47:
    case 0x48:
    case 0x49:
    case 0x4a:
    case 0x4b:
    case 0x4c:
    case 0x4d:
    case 0x4e:
    case 0x4f:
      iVar3 = *(int *)(param_1 * 2 + 0x6ae);
      if (iVar3 != -1) {
        FUN_1090_00e4(iVar3);
      }
      break;
    case 0x50:
      FUN_1020_10ce();
    }
    iVar3 = DAT_10d8_023a;
    if (DAT_10d8_023e == 0) {
      DAT_10d8_023a = 0;
      param_1 = iVar3;
      uVar1 = DAT_10d8_023c;
    }
    else {
      DAT_10d8_0240 = 0;
      iVar3 = FUN_1040_0ff4();
      uVar1 = DAT_10d8_023c;
      if (iVar3 != 0) {
        DAT_10d8_023e = 0;
      }
    }
  } while( true );
}


