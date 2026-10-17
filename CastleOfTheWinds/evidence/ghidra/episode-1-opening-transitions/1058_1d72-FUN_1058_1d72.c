// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1d72; signature and types are provisional.
// Calls: [USER::MESSAGEBOX, FUN_1060_0000]
// Callers: [FUN_1050_0714, TEXTFILEWNDPROC, FUN_10a8_00e4, FUN_1028_143a, FUN_1088_0b70, INVENTORYWNDPROC, FUN_1020_0ed0, OBJLISTWNDPROC, FUN_1018_0f7a, FUN_1000_0000, CHURCHDLGPROC]

void __stdcall16far FUN_1058_1d72(undefined2 param_1,undefined2 param_2,undefined2 param_3)

{
  int unaff_BP;
  undefined2 unaff_SS;
  undefined1 local_154 [256];
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  FUN_1060_0000(local_54,param_2);
  FUN_1060_0000(local_154,param_3);
  MESSAGEBOX(0x1060,param_1,local_54,unaff_SS,local_154,unaff_SS);
  return;
}


