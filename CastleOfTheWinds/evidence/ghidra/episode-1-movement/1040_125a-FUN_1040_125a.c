// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:125a; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1068_06d4, FUN_1040_140c, FUN_1090_340a, FUN_1028_04c4, FUN_1028_09dc, FUN_1040_1372, KERNEL::LOCALUNLOCK, FUN_1048_0298, FUN_1040_17f8, FUN_1090_07a4]
// Callers: [FUN_1040_0000]

void __stdcall16far FUN_1040_125a(undefined2 *param_1)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  undefined2 uVar4;
  undefined2 uVar5;
  
  uVar5 = *(undefined2 *)*param_1;
  uVar4 = 0x2cf0;
  iVar2 = LOCALLOCK();
  *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) & 0xf7;
  if (((int *)*(int *)(*DAT_10f8_4dea + 0x35) != (int *)0x0) &&
     (*(char *)(*(int *)*(int *)(*DAT_10f8_4dea + 0x35) + 1) == '\x11')) {
    iVar3 = *(int *)(*DAT_10f8_4dea + 0x4e);
    if (iVar3 != 0) {
      FUN_1068_06d4(7,DAT_10f8_4dea,iVar3);
      FUN_1040_17f8(DAT_10f8_4d1d,DAT_10f8_4d1c,iVar3);
      FUN_1028_04c4(uVar5);
      FUN_1028_09dc(iVar3);
      uVar4 = 0x1048;
      FUN_1048_0298(0,0x2dd);
    }
  }
  iVar3 = FUN_1040_1372(iVar2);
  if (iVar3 == 0) {
    if ((*(byte *)(iVar2 + 10) & 0x80) == 0) {
      FUN_1090_07a4(0,0,0,3,*(undefined2 *)*param_1);
    }
    *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) | 0x84;
    FUN_1090_340a(iVar2);
    *(undefined2 *)(iVar2 + 0x1a) =
         CONCAT11((char)((uint)*(undefined2 *)(iVar2 + 0x1a) >> 8),
                  (char)*(undefined2 *)(iVar2 + 0x1a) + -10);
    LOCALUNLOCK(0x1090,*(undefined2 *)*param_1);
  }
  else {
    bVar1 = *(byte *)(iVar2 + 10);
    *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) | 0x85;
    *(byte *)(iVar2 + 0xb) = *(byte *)(iVar2 + 0xb) & 0xfd;
    if ((bVar1 & 0x80) == 0) {
      uVar4 = 0x1090;
      FUN_1090_07a4(0,0,0,3,*(undefined2 *)*param_1);
    }
    *(undefined2 *)(iVar2 + 0x1a) =
         CONCAT11(*(undefined1 *)(iVar2 + 0x1b),*(char *)(iVar2 + 0x1a) + -10);
    LOCALUNLOCK(uVar4,*(undefined2 *)*param_1);
    FUN_1040_140c(param_1);
  }
  return;
}


