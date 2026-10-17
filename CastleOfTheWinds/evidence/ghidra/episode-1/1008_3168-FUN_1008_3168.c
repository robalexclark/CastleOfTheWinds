// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:3168; signature and types are provisional.
// Calls: [FUN_1008_0d4c, FUN_1068_1afa, FUN_1068_1a62, FUN_1068_0162, FUN_1068_07c2, FUN_1068_134c, FUN_1080_15a0, KERNEL::FREEPROCINSTANCE, FUN_1048_05f2, KERNEL::MAKEPROCINSTANCE, FUN_1068_1ce4, FUN_1058_18f6, FUN_10a8_0000, FUN_1008_350c, USER::DIALOGBOX, USER::INVALIDATERECT]
// Callers: [CREATECHARDLGPROC]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

undefined2 __stdcall16far FUN_1008_3168(undefined2 param_1)

{
  undefined1 *puVar1;
  undefined2 *puVar2;
  int *piVar3;
  int iVar4;
  undefined1 *puVar5;
  undefined2 *puVar6;
  long lVar7;
  undefined2 uVar8;
  
  FUN_1048_05f2();
  if (DAT_10f8_4958 != 0) {
    INVALIDATERECT(0x1048,1,0,0,DAT_10f8_4958);
  }
  DAT_10f8_4cfe = 10;
  DAT_10f8_4cfc = 10;
  DAT_10f8_4d02 = 5;
  DAT_10f8_4d00 = 5;
  DAT_10f8_4ce8 = _DAT_10f8_4cec;
  DAT_10f8_4cea = _DAT_10f8_4cee;
  puVar5 = (undefined1 *)&DAT_10f8_4cf4;
  for (iVar4 = 4; iVar4 != 0; iVar4 = iVar4 + -1) {
    puVar1 = puVar5;
    puVar5 = puVar5 + 1;
    *puVar1 = 0;
  }
  puVar5 = (undefined1 *)&DAT_10f8_4cf0;
  for (iVar4 = 4; iVar4 != 0; iVar4 = iVar4 + -1) {
    puVar1 = puVar5;
    puVar5 = puVar5 + 1;
    *puVar1 = 0;
  }
  puVar5 = (undefined1 *)&DAT_10f8_4cf8;
  for (iVar4 = 4; iVar4 != 0; iVar4 = iVar4 + -1) {
    puVar1 = puVar5;
    puVar5 = puVar5 + 1;
    *puVar1 = 0;
  }
  puVar5 = (undefined1 *)&DAT_10f8_4d2e;
  for (iVar4 = 0x10; iVar4 != 0; iVar4 = iVar4 + -1) {
    puVar1 = puVar5;
    puVar5 = puVar5 + 1;
    *puVar1 = 0;
  }
  DAT_10f8_4d14 = 100;
  DAT_10f8_4d16 = 100;
  DAT_10f8_4d08 = 0;
  DAT_10f8_4d06 = 0;
  DAT_10f8_4d0c = 0;
  DAT_10f8_4d0a = 0;
  DAT_10f8_4d04 = 1;
  DAT_10f8_4d20 = 1;
  DAT_10f8_4d1a = DAT_10f8_4d1a & 0xfd;
  iVar4 = 0;
  DAT_10f8_4d0e = 0;
  DAT_10f8_4d12 = 0;
  DAT_10f8_4d10 = 0;
  do {
    FUN_1080_15a0(1,iVar4);
    iVar4 = iVar4 + 1;
  } while (iVar4 < 4);
  puVar6 = (undefined2 *)&DAT_10f8_4918;
  for (iVar4 = 0x40; iVar4 != 0; iVar4 = iVar4 + -1) {
    puVar2 = puVar6;
    puVar6 = (undefined2 *)((int)puVar6 + 1);
    *(undefined1 *)puVar2 = 0;
  }
  DAT_10f8_4c64 = 0;
  DAT_10f8_4c62 = 0;
  DAT_10f8_3cfa = 1;
  DAT_10f8_3cfc = 0;
  puVar5 = (undefined1 *)&DAT_10f8_4c52;
  for (iVar4 = 7; iVar4 != 0; iVar4 = iVar4 + -1) {
    puVar1 = puVar5;
    puVar5 = puVar5 + 1;
    *puVar1 = 0;
  }
  iVar4 = FUN_1068_1a62();
  if ((iVar4 != 0) && (piVar3 = (int *)FUN_1068_07c2(1,1,0x10,0), piVar3 != (int *)0x0)) {
    *(byte *)(*piVar3 + 9) = *(byte *)(*piVar3 + 9) | 1;
    iVar4 = FUN_1068_0162(1,0xd,DAT_10f8_4dea,piVar3);
    if ((iVar4 != 0) && (piVar3 = (int *)FUN_1068_07c2(1,2,6,0), piVar3 != (int *)0x0)) {
      *(byte *)(*piVar3 + 9) = *(byte *)(*piVar3 + 9) | 1;
      iVar4 = FUN_1068_0162(1,2,DAT_10f8_4dea,piVar3);
      if (iVar4 != 0) {
        FUN_1068_134c(2,piVar3);
        FUN_1068_1ce4();
        iVar4 = FUN_1068_1afa();
        if (((iVar4 != 0) && (iVar4 = FUN_1068_0162(1,0xe,DAT_10f8_4dea,iVar4), iVar4 != 0)) &&
           (iVar4 = FUN_1008_0d4c(0), iVar4 != 0)) {
          FUN_1058_18f6(0,0x5dc,0);
          uVar8 = 0x1030;
          lVar7 = MAKEPROCINSTANCE(0x1058,DAT_10f8_3d28,0x2308);
          if (lVar7 == 0) {
            FUN_10a8_0000(5);
          }
          else {
            DIALOGBOX(0x2cf0,lVar7,param_1,0x133,0);
            FREEPROCINSTANCE(0x2cf0,(int)lVar7);
          }
          FUN_1008_350c(uVar8);
          return 1;
        }
      }
    }
  }
  return 0;
}


