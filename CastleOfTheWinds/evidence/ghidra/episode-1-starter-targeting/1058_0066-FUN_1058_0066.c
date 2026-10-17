// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:0066; signature and types are provisional.
// Calls: [USER::SCREENTOCLIENT, USER::GETCURSORPOS]
// Callers: [FUN_1038_04a4, FUN_1040_0eb2, FUN_10a8_0332, FUN_1040_0bf2, FUN_1038_081e]

undefined2 __stdcall16far FUN_1058_0066(int *param_1,int *param_2)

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
  uStack_4 = 0x10f8;
  GETCURSORPOS();
  SCREENTOCLIENT(0x2cf0,&local_8,unaff_SS);
  if (((((int)local_8 < 0) || (DAT_10f8_412c <= (int)local_8)) || ((int)local_6 < 0)) ||
     (DAT_10f8_412e <= (int)local_6)) {
    uVar1 = 0;
  }
  else {
    uVar2 = (int)local_6 >> 0xf;
    *param_2 = (((int)((local_6 ^ uVar2) - uVar2) >> 5 ^ uVar2) - uVar2) + DAT_10f8_4be8;
    uVar2 = (int)local_8 >> 0xf;
    *param_1 = (((int)((local_8 ^ uVar2) - uVar2) >> 5 ^ uVar2) - uVar2) + DAT_10f8_3d84;
    uVar1 = 1;
  }
  return uVar1;
}


