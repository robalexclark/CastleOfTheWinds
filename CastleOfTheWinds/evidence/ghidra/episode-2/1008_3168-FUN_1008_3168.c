// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:3168; signature and types are provisional.
// Calls: [FUN_1050_1b10, FUN_1050_07c0, FUN_1030_05ba, FUN_1050_1a78, FUN_1008_351a, KERNEL::FREEPROCINSTANCE, FUN_1050_0162, FUN_1040_131e, FUN_1068_14a6, FUN_1050_1362, FUN_1008_0d4c, FUN_1050_1cfc, KERNEL::MAKEPROCINSTANCE, USER::INVALIDATERECT, FUN_1090_0000, USER::DIALOGBOX, FUN_1050_1a40]
// Callers: [CREATECHARDLGPROC]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

undefined2 __stdcall16far FUN_1008_3168(undefined2 param_1)

{
  undefined1 *puVar1;
  int *piVar2;
  int iVar3;
  undefined1 *puVar4;
  long lVar5;
  undefined2 uVar6;
  
  FUN_1030_05ba();
  if (DAT_10d8_4a5e != 0) {
    INVALIDATERECT(0x1030,1,0,0,DAT_10d8_4a5e);
  }
  DAT_10d8_4e04 = 10;
  DAT_10d8_4e02 = 10;
  DAT_10d8_4e08 = 5;
  DAT_10d8_4e06 = 5;
  DAT_10d8_4dee = _DAT_10d8_4df2;
  DAT_10d8_4df0 = _DAT_10d8_4df4;
  puVar4 = (undefined1 *)&DAT_10d8_4dfa;
  for (iVar3 = 4; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar1 = puVar4;
    puVar4 = puVar4 + 1;
    *puVar1 = 0;
  }
  puVar4 = (undefined1 *)&DAT_10d8_4df6;
  for (iVar3 = 4; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar1 = puVar4;
    puVar4 = puVar4 + 1;
    *puVar1 = 0;
  }
  puVar4 = (undefined1 *)&DAT_10d8_4dfe;
  for (iVar3 = 4; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar1 = puVar4;
    puVar4 = puVar4 + 1;
    *puVar1 = 0;
  }
  puVar4 = (undefined1 *)&DAT_10d8_4e34;
  for (iVar3 = 0x1b; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar1 = puVar4;
    puVar4 = puVar4 + 1;
    *puVar1 = 0;
  }
  DAT_10d8_4e1a = 100;
  DAT_10d8_4e1c = 100;
  DAT_10d8_4e0e = 0;
  DAT_10d8_4e0c = 0;
  DAT_10d8_4e12 = 0;
  DAT_10d8_4e10 = 0;
  DAT_10d8_4e0a = 1;
  DAT_10d8_4e26 = 1;
  DAT_10d8_4e20 = DAT_10d8_4e20 & 0xfd;
  iVar3 = 0;
  DAT_10d8_4e14 = 0;
  DAT_10d8_4e18 = 0;
  DAT_10d8_4e16 = 0;
  do {
    FUN_1068_14a6(1,iVar3);
    iVar3 = iVar3 + 1;
  } while (iVar3 < 4);
  puVar4 = (undefined1 *)&DAT_10d8_4a1e;
  for (iVar3 = 0x40; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar1 = puVar4;
    puVar4 = puVar4 + 1;
    *puVar1 = 0;
  }
  DAT_10d8_4d6a = 0;
  DAT_10d8_4d68 = 0;
  DAT_10d8_3d0a = 1;
  DAT_10d8_3d0c = 0;
  puVar4 = (undefined1 *)&DAT_10d8_4d58;
  for (iVar3 = 7; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar1 = puVar4;
    puVar4 = puVar4 + 1;
    *puVar1 = 0;
  }
  iVar3 = FUN_1050_1a78();
  if ((iVar3 != 0) && (piVar2 = (int *)FUN_1050_07c0(1,1,0x10,0), piVar2 != (int *)0x0)) {
    *(byte *)(*piVar2 + 9) = *(byte *)(*piVar2 + 9) | 1;
    iVar3 = FUN_1050_0162(1,0xd,DAT_10d8_4ef0,piVar2);
    if ((iVar3 != 0) && (piVar2 = (int *)FUN_1050_07c0(6,10,5,0), piVar2 != (int *)0x0)) {
      *(byte *)(*piVar2 + 9) = *(byte *)(*piVar2 + 9) | 1;
      FUN_1050_1362(10,piVar2);
      iVar3 = FUN_1050_0162(1,10,DAT_10d8_4ef0,piVar2);
      if (iVar3 != 0) {
        FUN_1050_1cfc();
        iVar3 = FUN_1050_1b10();
        if (((iVar3 != 0) && (iVar3 = FUN_1050_0162(1,0xe,DAT_10d8_4ef0,iVar3), iVar3 != 0)) &&
           (iVar3 = FUN_1008_0d4c(0), iVar3 != 0)) {
          DAT_10d8_4d68 = 0x24f8;
          DAT_10d8_4d6a = 1;
          uVar6 = 0x1018;
          lVar5 = MAKEPROCINSTANCE(0x1050,DAT_10d8_3d38,0x2332);
          if (lVar5 == 0) {
            FUN_1090_0000(5);
          }
          else {
            DIALOGBOX(0x32f0,lVar5,param_1,0x133,0);
            FREEPROCINSTANCE(0x32f0,(int)lVar5);
          }
          FUN_1008_351a(uVar6);
          FUN_1040_131e(0x758,0);
          FUN_1050_1a40();
          return 1;
        }
      }
    }
  }
  return 0;
}


