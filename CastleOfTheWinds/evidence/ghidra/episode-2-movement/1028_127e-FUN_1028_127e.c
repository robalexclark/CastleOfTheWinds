// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:127e; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1078_0ed4, FUN_1050_06d2, FUN_1078_58de, FUN_1028_181c, KERNEL::LOCALLOCK, FUN_1028_1430, FUN_1030_0298, FUN_10d0_049e, FUN_1028_1396, FUN_10d0_09b6]
// Callers: [FUN_1028_0000]

void __stdcall16far FUN_1028_127e(undefined2 *param_1)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  undefined2 uVar4;
  undefined2 uVar5;
  
  uVar5 = *(undefined2 *)*param_1;
  uVar4 = 0x32f0;
  iVar2 = LOCALLOCK();
  *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) & 0xf7;
  if (((int *)*(int *)(*DAT_10d8_4ef0 + 0x35) != (int *)0x0) &&
     (*(char *)(*(int *)*(int *)(*DAT_10d8_4ef0 + 0x35) + 1) == '\x11')) {
    iVar3 = *(int *)(*DAT_10d8_4ef0 + 0x4e);
    if (iVar3 != 0) {
      FUN_1050_06d2(7,DAT_10d8_4ef0,iVar3);
      FUN_1028_181c(DAT_10d8_4e23,DAT_10d8_4e22,iVar3);
      FUN_10d0_049e(uVar5);
      FUN_10d0_09b6(iVar3);
      uVar4 = 0x1030;
      FUN_1030_0298(0,0x2dd);
    }
  }
  iVar3 = FUN_1028_1396(iVar2);
  if (iVar3 == 0) {
    if ((*(byte *)(iVar2 + 10) & 0x80) == 0) {
      FUN_1078_0ed4(0,0,0,3,*(undefined2 *)*param_1);
    }
    *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) | 0x84;
    FUN_1078_58de(iVar2);
    *(undefined2 *)(iVar2 + 0x1a) =
         CONCAT11((char)((uint)*(undefined2 *)(iVar2 + 0x1a) >> 8),
                  (char)*(undefined2 *)(iVar2 + 0x1a) + -10);
    LOCALUNLOCK(0x1078,*(undefined2 *)*param_1);
  }
  else {
    bVar1 = *(byte *)(iVar2 + 10);
    *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) | 0x85;
    *(byte *)(iVar2 + 0xb) = *(byte *)(iVar2 + 0xb) & 0xfd;
    if ((bVar1 & 0x80) == 0) {
      uVar4 = 0x1078;
      FUN_1078_0ed4(0,0,0,3,*(undefined2 *)*param_1);
    }
    *(undefined2 *)(iVar2 + 0x1a) =
         CONCAT11(*(undefined1 *)(iVar2 + 0x1b),*(char *)(iVar2 + 0x1a) + -10);
    LOCALUNLOCK(uVar4,*(undefined2 *)*param_1);
    FUN_1028_1430(param_1);
  }
  return;
}


