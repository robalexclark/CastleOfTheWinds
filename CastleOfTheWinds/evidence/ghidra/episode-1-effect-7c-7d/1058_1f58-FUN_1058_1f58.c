// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1f58; signature and types are provisional.
// Calls: [USER::MESSAGEBOX, KERNEL::LOCALALLOC, FUN_1048_05f2]
// Callers: [FUN_10b0_1efc, FUN_1068_0000, FUN_1080_0000, FUN_10b0_22e6, FUN_10b0_0ba6, FUN_10b0_1ba0, FUN_1068_1a62, FUN_1060_5344, FUN_1008_1328, FUN_10b0_2776, FUN_1068_00a8, FUN_1060_51d4, FUN_1030_0e16, FUN_10b0_0000, FUN_1060_523a, FUN_1098_1228, FUN_1080_03e0, FUN_10b8_071a, FUN_10b0_1a82, FUN_10b0_191c, NUMBERDLGPROC, FUN_1088_0000, FUN_1098_0000, FUN_10b0_2452, FUN_10b8_0000]

void __stdcall16far FUN_1058_1f58(undefined2 param_1,undefined2 param_2)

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
    uVar3 = DAT_10f8_4cc0;
    MESSAGEBOX(0x2cf0,0x10,0xb8,0x10f8,0x4b6,0x10f8);
    unaff_CS = 0x1048;
    FUN_1048_05f2(uVar3,uVar4);
    bVar1 = true;
  }
  return;
}


