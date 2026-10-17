// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1008:35b8; signature and types are provisional.
// Calls: [FUN_1058_16e4, FUN_1000_1e96, FUN_1008_27ba, FUN_1008_29e6, FUN_1058_16b6, FUN_1048_0298]
// Callers: [DUNGEONWNDPROC, FUN_10b0_0ba6]

void __cdecl16far FUN_1008_35b8(void)

{
  uint uVar1;
  uint uVar2;
  undefined2 uVar3;
  int in_DX;
  int extraout_DX;
  int iVar4;
  int iVar5;
  
  iVar5 = 0;
  if ((char)DAT_10f8_4d8e != '\0') {
    if ((DAT_10f8_4eb7 & 1) == 0) {
      FUN_1048_0298(1,0x1c9);
      in_DX = extraout_DX;
    }
    iVar5 = FUN_1008_27ba();
  }
  uVar1 = FUN_1058_16b6();
  iVar4 = in_DX;
  uVar2 = FUN_1058_16e4();
  DAT_10f8_0834 = uVar2 + uVar1;
  DAT_10f8_0836 = iVar4 + in_DX + (uint)CARRY2(uVar2,uVar1);
  if ((DAT_10f8_4eb7 & 1) == 0) {
    uVar3 = 5;
  }
  else {
    uVar3 = 6;
  }
  FUN_1000_1e96(uVar3);
  if (iVar5 != 0) {
    FUN_1008_29e6();
  }
  return;
}


