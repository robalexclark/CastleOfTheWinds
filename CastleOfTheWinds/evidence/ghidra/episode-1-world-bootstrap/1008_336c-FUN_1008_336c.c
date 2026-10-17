// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:336c; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, FUN_1068_00f0, FUN_1058_1fac, USER::DESTROYICON, FUN_10b0_215a, FUN_1050_1b22, FUN_1068_19e8, FUN_1050_1af4, FUN_10a0_20f2, USER::DESTROYWINDOW, FUN_10b0_2cf2, FUN_1028_04c4, USER::GETMENU, FUN_10a8_1e5c, USER::RELEASECAPTURE, FUN_1000_1e46]
// Callers: [FUN_1000_1e96]

void __cdecl16far FUN_1008_336c(void)

{
  undefined1 *puVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  undefined1 *puVar5;
  undefined2 uVar6;
  undefined2 uVar7;
  
  if (DAT_10f8_0098 != 0) {
    RELEASECAPTURE();
    DAT_10f8_0098 = 0;
  }
  FUN_1050_1b22();
  FUN_1050_1af4();
  FUN_10b0_215a();
  FUN_10b0_2cf2();
  FUN_10a0_20f2();
  DAT_10f8_0096 = 0xffff;
  DAT_10f8_4eb7 = DAT_10f8_4eb7 & 0xe6;
  if (DAT_10f8_4dea != 0) {
    FUN_1068_00f0(DAT_10f8_4dea);
  }
  DAT_10f8_4dea = 0;
  DAT_10f8_0090 = 2;
  DAT_10f8_0092 = 1;
  DAT_10f8_0094 = 0;
  DAT_10f8_4d26 = 0;
  FUN_1068_19e8();
  uVar6 = 0x1028;
  FUN_1028_04c4();
  if (DAT_10f8_4d88 != 0) {
    uVar6 = 0x2cf0;
    DESTROYWINDOW(0x1028,DAT_10f8_4d88);
  }
  puVar5 = (undefined1 *)&DAT_10f8_4b60;
  for (iVar2 = 0x88; iVar2 != 0; iVar2 = iVar2 + -1) {
    puVar1 = puVar5;
    puVar5 = puVar5 + 1;
    *puVar1 = 0;
  }
  uVar7 = 0x2cf0;
  INVALIDATERECT(uVar6,1,0,0,DAT_10f8_4eae);
  iVar3 = 0x522;
  iVar2 = 10;
  do {
    if (*(int *)(iVar3 + 10) != 0) {
      uVar7 = 0x1058;
      FUN_1058_1fac(*(undefined2 *)(iVar3 + 10));
      *(undefined2 *)(iVar3 + 10) = 0;
    }
    if (*(int *)(iVar3 + 0xc) != 0) {
      uVar7 = 0x1068;
      FUN_1068_00f0(*(undefined2 *)(iVar3 + 0xc));
      *(undefined2 *)(iVar3 + 0xc) = 0;
    }
    iVar3 = iVar3 + 0xe;
    iVar2 = iVar2 + -1;
  } while (iVar2 != 0);
  if (DAT_10f8_4ce6 != 0) {
    uVar7 = 0x1058;
    FUN_1058_1fac(DAT_10f8_4ce6);
    DAT_10f8_4ce6 = 0;
  }
  DAT_10f8_4e1e = 0;
  if (DAT_10f8_4154 != 0) {
    uVar7 = 0x1058;
    FUN_1058_1fac(DAT_10f8_4154);
    DAT_10f8_4154 = 0;
  }
  DAT_10f8_4de0 = 0;
  if (DAT_10f8_0504 != 0) {
    uVar7 = 0x1058;
    FUN_1058_1fac(DAT_10f8_0504);
    DAT_10f8_0504 = 0;
  }
  if (DAT_10f8_0506 != 0) {
    uVar7 = 0x1058;
    FUN_1058_1fac(DAT_10f8_0506);
    DAT_10f8_0506 = 0;
  }
  DAT_10f8_0508 = 0;
  GETMENU(uVar7,DAT_10f8_4cc0);
  uVar4 = 0x63a;
  do {
    if (*(char *)(uVar4 + 4) != -2) {
      *(undefined1 *)(uVar4 + 4) = 0xff;
    }
    uVar4 = uVar4 + 0xc;
  } while (uVar4 < 0x7ea);
  puVar5 = (undefined1 *)&DAT_10f8_081c;
  for (iVar2 = 0x14; iVar2 != 0; iVar2 = iVar2 + -1) {
    puVar1 = puVar5;
    puVar5 = puVar5 + 1;
    *puVar1 = 0xff;
  }
  uVar6 = 0x2cf0;
  FUN_10a8_1e5c();
  if (DAT_10f8_4d23 != '\0') {
    uVar6 = DAT_10f8_4d24;
    DESTROYICON(0x10a8,DAT_10f8_4d24);
    DAT_10f8_4d24 = 0;
  }
  FUN_1000_1e46(uVar6);
  return;
}


