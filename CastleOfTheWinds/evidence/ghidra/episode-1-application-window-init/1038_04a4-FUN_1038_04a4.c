// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1038:04a4; signature and types are provisional.
// Calls: [FUN_10a8_00e4, FUN_1038_0af6, FUN_1040_0bf2, FUN_1040_082c, FUN_1040_0f78, FUN_1040_0d12, FUN_10b0_01fe, FUN_10b0_0000, FUN_1040_0eb2, FUN_1040_09d4, FUN_1040_0fa0, FUN_1038_0e2e, FUN_1058_0066, FUN_1020_0df0, FUN_1038_10ce, FUN_1008_0d4c, FUN_1048_0674, FUN_1058_0bb0, FUN_1000_1e96, FUN_1040_088e, FUN_1038_0f62, FUN_1058_0ff6, FUN_1048_062a, USER::MESSAGEBEEP, USER::SETCURSOR, USER::RELEASECAPTURE, FUN_1040_1686, FUN_1040_0000, FUN_1058_00ea, FUN_1040_0aee, FUN_10a8_0332, FUN_1040_0972, FUN_1040_1116, FUN_1048_0298]
// Callers: [INVENTORYWNDPROC, TOOLBARWNDPROC, ZOOMWNDPROC, DUNGEONWNDPROC, WNDPROC, FUN_1038_081e]

void __stdcall16far FUN_1038_04a4(int param_1)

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
  uStack_4 = 0x10f8;
  uVar1 = DAT_10f8_032e;
  do {
    if (param_1 == 0) {
      DAT_10f8_032e = uVar1;
      return;
    }
    DAT_10f8_032e = uVar1;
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
      FUN_1040_0000(param_1);
      break;
    case 0xb:
      iVar3 = FUN_1058_0066(&local_8,&local_6);
      if (iVar3 == 0) {
LAB_1038_059a:
        MESSAGEBEEP(0x1058,0);
      }
      else {
        FUN_1040_088e(local_8,local_6);
      }
      break;
    case 0xc:
      FUN_1040_082c();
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
      FUN_1040_0eb2(param_1);
      break;
    case 0x15:
      FUN_1048_0298(0,0x207);
      DAT_10f8_4eac = DAT_10f8_3d72;
      SETCURSOR(0x1048,DAT_10f8_3d72);
      DAT_10f8_032a = 0;
      DAT_10f8_0830 = 0xffff;
      if (DAT_10f8_0098 != 0) {
        RELEASECAPTURE(0x2cf0);
        DAT_10f8_0098 = 0;
      }
      break;
    case 0x16:
      iVar3 = FUN_1058_0066(&local_8,&local_6);
      if (iVar3 == 0) goto LAB_1038_059a;
      FUN_1040_09d4(local_8,local_6);
      break;
    case 0x17:
      FUN_1040_0972();
      break;
    case 0x18:
      iVar3 = FUN_1058_0066(&local_8,&local_6);
      if (iVar3 == 0) goto LAB_1038_059a;
      FUN_1040_0aee(local_8,local_6);
      break;
    case 0x19:
      FUN_1048_062a();
      break;
    case 0x1a:
      iVar3 = FUN_1058_0066(&local_8,&local_6);
      if (iVar3 == 0) goto LAB_1038_059a;
      FUN_1048_0674(local_8,local_6);
      break;
    case 0x1c:
      FUN_1038_0af6();
      break;
    case 0x1d:
      FUN_1040_0f78();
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
      FUN_1040_0fa0(param_1);
      break;
    case 0x27:
      FUN_1040_1116();
      break;
    case 0x28:
      FUN_1058_0bb0(1,0x32);
      break;
    case 0x29:
      FUN_10a8_0332();
      break;
    case 0x2a:
      FUN_1040_1686();
      break;
    case 0x33:
      if ((DAT_10f8_4d88 != 0) || (iVar3 = FUN_1008_0d4c(0), iVar3 != 0)) {
        FUN_1020_0df0();
        uVar1 = 2;
        goto LAB_1038_06c8;
      }
      break;
    case 0x35:
      iVar3 = FUN_1058_0066(&local_8,&local_6);
      if (iVar3 == 0) goto LAB_1038_059a;
      FUN_1040_0d12(local_8,local_6);
      break;
    case 0x36:
      FUN_1040_0bf2();
      break;
    case 0x37:
      uVar1 = 3;
      goto LAB_1038_06c8;
    case 0x39:
      DAT_10f8_032e = 0;
      DAT_10f8_4944 = 1;
      FUN_1058_0bb0(0,uVar1);
      DAT_10f8_4944 = 0;
      break;
    case 0x3a:
      FUN_1038_0e2e();
      break;
    case 0x3b:
      FUN_1038_0f62();
      break;
    case 0x3c:
      FUN_1058_00ea(&local_8,&local_6);
      uVar2 = DAT_10f8_4d68 >> 1;
      if (local_6 < uVar2) {
        DAT_10f8_4ce2 = 0;
      }
      else if (DAT_10f8_0480 < uVar2 + local_6) {
        DAT_10f8_4ce2 = DAT_10f8_0480 - DAT_10f8_4d68;
      }
      else {
        DAT_10f8_4ce2 = local_6 - uVar2;
      }
      uVar2 = DAT_10f8_495e >> 1;
      if (local_8 < uVar2) {
        DAT_10f8_495a = 0;
      }
      else if (DAT_10f8_0482 < uVar2 + local_8) {
        DAT_10f8_495a = DAT_10f8_0482 - DAT_10f8_495e;
      }
      else {
        DAT_10f8_495a = local_8 - uVar2;
      }
    case 0x34:
    case 0x38:
      uVar1 = 1;
LAB_1038_06c8:
      FUN_1000_1e96(uVar1);
      break;
    case 0x3d:
      if (DAT_10f8_48c2 == '\0') goto switchD_1038_04cb_caseD_3e;
      FUN_10b0_01fe((undefined1 *)&DAT_10f8_48c2);
      break;
    case 0x3e:
switchD_1038_04cb_caseD_3e:
      FUN_10b0_0000();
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
      iVar3 = *(int *)(param_1 * 2 + 0x790);
      if (iVar3 != -1) {
        FUN_10a8_00e4(iVar3);
      }
      break;
    case 0x50:
      FUN_1038_10ce();
    }
    iVar3 = DAT_10f8_032c;
    if (DAT_10f8_0330 == 0) {
      DAT_10f8_032c = 0;
      param_1 = iVar3;
      uVar1 = DAT_10f8_032e;
    }
    else {
      DAT_10f8_0332 = 0;
      iVar3 = FUN_1058_0ff6();
      uVar1 = DAT_10f8_032e;
      if (iVar3 != 0) {
        DAT_10f8_0330 = 0;
      }
    }
  } while( true );
}


