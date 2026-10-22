// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1f56; signature and types are provisional.
// Calls: [FUN_1030_05ba, KERNEL::LOCALALLOC, USER::MESSAGEBOX]
// Callers: [FUN_1068_0000, FUN_1098_0ba6, FUN_1098_0000, FUN_1050_0000, FUN_1050_1a78, FUN_1008_1328, FUN_1048_54a8, FUN_1070_0000, FUN_1048_55b2, FUN_1098_1ffc, FUN_1098_1a1c, FUN_10a0_0000, FUN_1080_0000, FUN_1098_1b82, FUN_1018_0e2c, NUMBERDLGPROC, FUN_1050_00a8, FUN_1080_1c88, FUN_1098_23e6, FUN_1098_1ca0, FUN_10a0_07aa, FUN_1068_03e0, FUN_1048_5442, FUN_1098_2552, FUN_1098_2876]

void __stdcall16far FUN_1040_1f56(undefined2 param_1,undefined2 param_2)

{
  bool bVar1;
  int iVar2;
  undefined2 unaff_CS;
  undefined2 uVar3;
  undefined2 uVar4;
  
  bVar1 = false;
  while( true ) {
    uVar4 = param_2;
    iVar2 = LOCALALLOC(unaff_CS,param_1);
    if ((iVar2 != 0) || (bVar1)) break;
    uVar3 = DAT_10d8_4dc6;
    MESSAGEBOX(0x32f0,0x10,0xb8,0x10d8,0x3be,0x10d8);
    unaff_CS = 0x1030;
    FUN_1030_05ba(uVar3,uVar4);
    bVar1 = true;
  }
  return;
}


