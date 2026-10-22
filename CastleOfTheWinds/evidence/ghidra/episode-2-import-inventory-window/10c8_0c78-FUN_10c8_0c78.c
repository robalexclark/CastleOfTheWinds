// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:0c78; signature and types are provisional.
// Calls: [USER::INVALIDATERECT]
// Callers: [FUN_10c8_087c, FUN_10d0_1414, FUN_10c8_0ed2, INVENTORYWNDPROC]

void __stdcall16far FUN_10c8_0c78(int param_1)

{
  undefined2 unaff_CS;
  
  INVALIDATERECT(unaff_CS,1,param_1 * 10 + 0x790,0x10d8,DAT_10d8_4e8e);
  return;
}


