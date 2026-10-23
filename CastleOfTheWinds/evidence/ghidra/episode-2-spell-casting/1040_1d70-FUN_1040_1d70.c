// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1d70; signature and types are provisional.
// Calls: [FUN_1048_0000, USER::MESSAGEBOX]
// Callers: [FUN_10c8_0ed2, CHURCHDLGPROC, FUN_10d0_1414, FUN_1090_00e4, FUN_1070_2914, FUN_1000_0000, FUN_1098_0ba6, INVENTORYWNDPROC, FUN_1078_34b2, FUN_10c0_0f7a, OBJLISTWNDPROC]

void __stdcall16far FUN_1040_1d70(undefined2 param_1,undefined2 param_2,undefined2 param_3)

{
  int unaff_BP;
  undefined2 unaff_SS;
  undefined1 local_154 [256];
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  FUN_1048_0000(local_54,param_2);
  FUN_1048_0000(local_154,param_3);
  MESSAGEBOX(0x1048,param_1,local_54,unaff_SS,local_154,unaff_SS);
  return;
}


