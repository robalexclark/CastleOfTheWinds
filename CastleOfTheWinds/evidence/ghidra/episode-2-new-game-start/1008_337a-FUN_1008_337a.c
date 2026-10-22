// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:337a; signature and types are provisional.
// Calls: [FUN_1038_1d36, USER::INVALIDATERECT, FUN_1098_2df2, FUN_10d0_049e, USER::DESTROYWINDOW, USER::RELEASECAPTURE, FUN_1088_2172, USER::GETMENU, FUN_1000_1e2a, FUN_1050_19fe, FUN_1040_1faa, FUN_1098_225a, FUN_1050_00f0, FUN_1090_1e5c, USER::DESTROYICON, FUN_1038_1d08]
// Callers: [FUN_1000_1e7a]

void __cdecl16far FUN_1008_337a(void)

{
  undefined2 *puVar1;
  undefined1 *puVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  undefined2 *puVar6;
  undefined1 *puVar7;
  undefined2 uVar8;
  undefined2 uVar9;
  
  if (DAT_10d8_0098 != 0) {
    RELEASECAPTURE();
    DAT_10d8_0098 = 0;
  }
  FUN_1038_1d36();
  FUN_1038_1d08();
  FUN_1098_225a();
  FUN_1098_2df2();
  FUN_1088_2172();
  DAT_10d8_0096 = 0xffff;
  DAT_10d8_4fcf = DAT_10d8_4fcf & 0xfe;
  if (DAT_10d8_4ef0 != 0) {
    FUN_1050_00f0(DAT_10d8_4ef0);
  }
  DAT_10d8_4ef0 = 0;
  DAT_10d8_0090 = 2;
  DAT_10d8_0092 = 1;
  DAT_10d8_0094 = 0;
  DAT_10d8_4e2c = 0;
  FUN_1050_19fe();
  uVar8 = 0x10d0;
  FUN_10d0_049e();
  if (DAT_10d8_4e8e != 0) {
    uVar8 = 0x32f0;
    DESTROYWINDOW(0x10d0,DAT_10d8_4e8e);
  }
  puVar6 = (undefined2 *)&DAT_10d8_4c66;
  for (iVar3 = 0x88; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar1 = puVar6;
    puVar6 = (undefined2 *)((int)puVar6 + 1);
    *(undefined1 *)puVar1 = 0;
  }
  uVar9 = 0x32f0;
  INVALIDATERECT(uVar8,1,0,0,DAT_10d8_4fc6);
  iVar4 = 0x42a;
  iVar3 = 0xc;
  do {
    if (*(int *)(iVar4 + 10) != 0) {
      uVar9 = 0x1040;
      FUN_1040_1faa(*(undefined2 *)(iVar4 + 10));
      *(undefined2 *)(iVar4 + 10) = 0;
    }
    if (*(int *)(iVar4 + 0xc) != 0) {
      uVar9 = 0x1050;
      FUN_1050_00f0(*(undefined2 *)(iVar4 + 0xc));
      *(undefined2 *)(iVar4 + 0xc) = 0;
    }
    iVar4 = iVar4 + 0xe;
    iVar3 = iVar3 + -1;
  } while (iVar3 != 0);
  if (DAT_10d8_4dec != 0) {
    uVar9 = 0x1040;
    FUN_1040_1faa(DAT_10d8_4dec);
    DAT_10d8_4dec = 0;
  }
  DAT_10d8_4f1e = 0;
  if (DAT_10d8_425a != 0) {
    uVar9 = 0x1040;
    FUN_1040_1faa(DAT_10d8_425a);
    DAT_10d8_425a = 0;
  }
  DAT_10d8_4ee6 = 0;
  if (DAT_10d8_040c != 0) {
    uVar9 = 0x1040;
    FUN_1040_1faa(DAT_10d8_040c);
    DAT_10d8_040c = 0;
  }
  if (DAT_10d8_040e != 0) {
    uVar9 = 0x1040;
    FUN_1040_1faa(DAT_10d8_040e);
    DAT_10d8_040e = 0;
  }
  DAT_10d8_0410 = 0;
  GETMENU(uVar9,DAT_10d8_4dc6);
  uVar5 = 0x558;
  do {
    if (*(char *)(uVar5 + 4) != -2) {
      *(undefined1 *)(uVar5 + 4) = 0xff;
    }
    uVar5 = uVar5 + 0xc;
  } while (uVar5 < 0x708);
  puVar7 = (undefined1 *)&DAT_10d8_073a;
  for (iVar3 = 0x14; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar2 = puVar7;
    puVar7 = puVar7 + 1;
    *puVar2 = 0xff;
  }
  uVar8 = 0x32f0;
  FUN_1090_1e5c();
  if (DAT_10d8_4e29 != '\0') {
    uVar8 = DAT_10d8_4e2a;
    DESTROYICON(0x1090,DAT_10d8_4e2a);
    DAT_10d8_4e2a = 0;
  }
  FUN_1000_1e2a(uVar8);
  return;
}


