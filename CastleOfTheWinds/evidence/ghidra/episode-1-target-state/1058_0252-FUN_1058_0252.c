// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:0252; signature and types are provisional.
// Calls: [USER::SCREENTOCLIENT, USER::GETCURSORPOS, FUN_1058_01c2]
// Callers: [FUN_1048_062a, FUN_10a8_07b4]

void __stdcall16far FUN_1058_0252(int param_1)

{
  uint uVar1;
  int unaff_BP;
  int iVar2;
  undefined2 unaff_SS;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (param_1 == 0) {
    iVar2 = 0;
  }
  else {
    uVar1 = (uint)(DAT_10f8_4134 * 3) >> 1;
    iVar2 = -6 - ((uVar1 - 0x1a & ~-(uint)(uVar1 < 0x1a)) + 0x1a);
  }
  GETCURSORPOS();
  SCREENTOCLIENT(0x2cf0,&local_8,unaff_SS);
  if ((((local_8 < 0) || (DAT_10f8_412c <= local_8)) || (local_6 < iVar2)) ||
     (DAT_10f8_412e <= local_6)) {
    FUN_1058_01c2(DAT_10f8_4d1d,DAT_10f8_4d1c);
  }
  return;
}


