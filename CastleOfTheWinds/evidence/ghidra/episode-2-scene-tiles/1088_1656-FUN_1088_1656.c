// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:1656; signature and types are provisional.
// Calls: [FUN_1040_1266, FUN_1088_16be, USER::DRAWICON]
// Callers: [FUN_1088_03e0]

void __stdcall16far FUN_1088_1656(int param_1,undefined2 param_2)

{
  int iVar1;
  
  if ((DAT_10d8_4e20 & 1) == 0) {
    iVar1 = FUN_1040_1266(DAT_10d8_4e23,DAT_10d8_4e22);
    if (iVar1 != 0) {
      DRAWICON(0x1040,DAT_10d8_4e2a,((uint)DAT_10d8_4e22 - DAT_10d8_4cee) * 0x20,
               ((uint)DAT_10d8_4e23 - DAT_10d8_3d92) * 0x20);
      if (param_1 != 0) {
        FUN_1088_16be(0,param_2);
      }
    }
  }
  return;
}


