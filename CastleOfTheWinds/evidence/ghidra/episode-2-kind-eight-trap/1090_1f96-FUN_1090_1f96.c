// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:1f96; signature and types are provisional.
// Calls: [FUN_1090_2006, USER::UPDATEWINDOW, FUN_1090_3808, FUN_1028_07a4]
// Callers: [FUN_1070_0c64, FUN_1090_01e0]

void __cdecl16far FUN_1090_1f96(void)

{
  int unaff_BP;
  undefined2 uVar1;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar1 = DAT_10d8_4fc6;
  UPDATEWINDOW();
  FUN_1090_3808(0);
  FUN_1090_2006(&local_8,&local_6,DAT_10d8_4e23,DAT_10d8_4e22);
  FUN_1028_07a4(local_8,local_6);
  if (DAT_10d8_00b6 != 0) {
    DAT_10d8_4e20 = DAT_10d8_4e20 | 1;
  }
  UPDATEWINDOW(0x1028,DAT_10d8_4fc6,uVar1);
  if (DAT_10d8_00b6 != 0) {
    DAT_10d8_4e20 = DAT_10d8_4e20 & 0xfe;
  }
  FUN_1090_3808(1);
  return;
}


