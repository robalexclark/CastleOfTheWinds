// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:01c0; signature and types are provisional.
// Calls: [USER::CLIENTTOSCREEN, USER::SETCURSORPOS]
// Callers: [FUN_1028_0ed6, FUN_1028_0c16, FUN_1028_0996, FUN_1040_0256, FUN_1028_0850, FUN_1028_0000]

void __stdcall16far FUN_1040_01c0(uint param_1,uint param_2)

{
  uint uVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined2 uVar2;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar1 = DAT_10d8_3d92 + DAT_10d8_4a64;
  param_1 = (DAT_10d8_3d92 - param_1 & ~-(uint)(DAT_10d8_3d92 < param_1)) + param_1;
  local_8 = (((param_1 - uVar1 & -(uint)(param_1 < uVar1)) + uVar1) - DAT_10d8_3d92) * 0x20 + 0x10;
  uVar1 = DAT_10d8_4cee + DAT_10d8_4e6e;
  param_2 = (DAT_10d8_4cee - param_2 & ~-(uint)(DAT_10d8_4cee < param_2)) + param_2;
  local_6 = (((param_2 - uVar1 & -(uint)(param_2 < uVar1)) + uVar1) - DAT_10d8_4cee) * 0x20 + 0x10;
  uVar2 = DAT_10d8_4fc6;
  CLIENTTOSCREEN(unaff_CS,&local_8,unaff_SS);
  SETCURSORPOS(0x32f0,local_6,local_8,uVar2);
  return;
}


