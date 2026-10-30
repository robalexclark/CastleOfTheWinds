// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:3808; signature and types are provisional.
// Calls: [FUN_1090_3780, USER::DRAWICON, FUN_1040_1f06, FUN_1088_08fa, FUN_1040_1e90, USER::RELEASEDC, USER::GETDC]
// Callers: [FUN_1068_070a, FUN_1090_1f96, FUN_1090_11bc]

void __stdcall16far FUN_1090_3808(int param_1)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  undefined2 uVar5;
  
  iVar4 = 0;
  uVar1 = (uint)DAT_10d8_4e22;
  uVar2 = (uint)DAT_10d8_4e23;
  if ((DAT_10d8_00b6 != 0) && (DAT_10d8_4fce == '\x01')) {
    uVar5 = 0x32f0;
    iVar3 = GETDC();
    if (iVar3 != 0) {
      uVar5 = 0x1040;
      iVar4 = FUN_1040_1e90(iVar3);
      if (iVar4 != 0) {
        uVar5 = 0x1088;
        FUN_1088_08fa(0,0,0,iVar4,(uVar1 * 0x40 + uVar2) * 3 + 0xcf2);
        if (param_1 != 0) {
          uVar5 = 0x32f0;
          DRAWICON(0x1088,DAT_10d8_4e2a,0,0);
        }
        FUN_1090_3780((uVar1 - DAT_10d8_4cee) * 0x20,(uVar2 - DAT_10d8_3d92) * 0x20,iVar4,iVar3);
      }
    }
    if (iVar3 != 0) {
      RELEASEDC(uVar5,iVar3);
    }
    if (iVar4 != 0) {
      FUN_1040_1f06(iVar4);
    }
  }
  return;
}


