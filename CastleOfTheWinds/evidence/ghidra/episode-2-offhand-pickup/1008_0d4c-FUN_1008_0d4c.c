// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:0d4c; signature and types are provisional.
// Calls: [USER::MESSAGEBOX, USER::CREATEWINDOW]
// Callers: [FUN_1098_0ba6, FUN_1020_04a4, FUN_1008_3168]

bool __stdcall16far FUN_1008_0d4c(undefined2 param_1)

{
  undefined2 unaff_CS;
  bool bVar1;
  undefined2 in_stack_0000fffa;
  
  CREATEWINDOW(unaff_CS,param_1,0,DAT_10d8_3d38,4,DAT_10d8_4dc6,DAT_10d8_4230,DAT_10d8_422e,0,0,0,
               0x4680,0xe2,0x10d8,0xe2,0x10d8,in_stack_0000fffa);
  bVar1 = DAT_10d8_4e8e != 0;
  if (!bVar1) {
    MESSAGEBOX(0x32f0,0x10,0xb8,0x10d8,0x13c,0x10d8);
  }
  return bVar1;
}


