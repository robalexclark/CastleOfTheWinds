// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:0066; signature and types are provisional.
// Calls: [USER::GETCURSORPOS, USER::SCREENTOCLIENT]
// Callers: [FUN_1020_081e, FUN_1028_0c16, FUN_1020_04a4, FUN_1028_0ed6, FUN_1090_0332]

undefined2 __stdcall16far FUN_1040_0066(int *param_1,int *param_2)

{
  undefined2 uVar1;
  uint uVar2;
  int unaff_BP;
  undefined2 unaff_SS;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  GETCURSORPOS();
  SCREENTOCLIENT(0x32f0,&local_8,unaff_SS);
  if (((((int)local_8 < 0) || (DAT_10d8_4232 <= (int)local_8)) || ((int)local_6 < 0)) ||
     (DAT_10d8_4234 <= (int)local_6)) {
    uVar1 = 0;
  }
  else {
    uVar2 = (int)local_6 >> 0xf;
    *param_2 = (((int)((local_6 ^ uVar2) - uVar2) >> 5 ^ uVar2) - uVar2) + DAT_10d8_4cee;
    uVar2 = (int)local_8 >> 0xf;
    *param_1 = (((int)((local_8 ^ uVar2) - uVar2) >> 5 ^ uVar2) - uVar2) + DAT_10d8_3d92;
    uVar1 = 1;
  }
  return uVar1;
}


