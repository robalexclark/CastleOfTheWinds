// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:3854; signature and types are provisional.
// Calls: [FUN_10a0_08c4, USER::RELEASEDC, USER::GETDC, USER::DRAWICON, FUN_1058_1e92, FUN_10a8_37cc, FUN_1058_1f08]
// Callers: [FUN_1080_070a, FUN_10a8_1f96, FUN_10a8_11bc]

void __stdcall16far FUN_10a8_3854(int param_1)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  undefined2 uVar5;
  
  iVar4 = 0;
  uVar1 = (uint)DAT_10f8_4d1c;
  uVar2 = (uint)DAT_10f8_4d1d;
  if ((DAT_10f8_00b6 != 0) && (DAT_10f8_4eb6 == '\x01')) {
    uVar5 = 0x2cf0;
    iVar3 = GETDC();
    if (iVar3 != 0) {
      uVar5 = 0x1058;
      iVar4 = FUN_1058_1e92(iVar3);
      if (iVar4 != 0) {
        uVar5 = 0x10a0;
        FUN_10a0_08c4(0,0,0,iVar4,(uVar1 * 0x40 + uVar2) * 3 + 0xce2);
        if (param_1 != 0) {
          uVar5 = 0x2cf0;
          DRAWICON(0x10a0,DAT_10f8_4d24,0,0);
        }
        FUN_10a8_37cc((uVar1 - DAT_10f8_4be8) * 0x20,(uVar2 - DAT_10f8_3d84) * 0x20,iVar4,iVar3);
      }
    }
    if (iVar3 != 0) {
      RELEASEDC(uVar5,iVar3);
    }
    if (iVar4 != 0) {
      FUN_1058_1f08(iVar4);
    }
  }
  return;
}


