// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1028:08fa; signature and types are provisional.
// Calls: [USER::SETRECT, USER::INVALIDATERECT]
// Callers: [FUN_1020_0ed0, FUN_10a8_1308, FUN_1068_1522, FUN_1058_1bae, FUN_1058_1b00]

void __cdecl16far FUN_1028_08fa(void)

{
  int unaff_BP;
  undefined2 *puVar1;
  int iVar2;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  SETRECT(unaff_CS,DAT_10f8_01d0,DAT_10f8_01ce * 5,0,0,local_c);
  INVALIDATERECT(0x2cf0,1,local_c,unaff_SS,DAT_10f8_4d88);
  SETRECT(0x2cf0,DAT_10f8_01d0 * 6,DAT_10f8_01ce,DAT_10f8_01d0,0,local_c);
  INVALIDATERECT(0x2cf0,1,local_c,unaff_SS,DAT_10f8_4d88);
  SETRECT(0x2cf0,DAT_10f8_01d0 * 6,DAT_10f8_01ce * 5,DAT_10f8_01d0,DAT_10f8_01ce << 2,local_c);
  INVALIDATERECT(0x2cf0,1,local_c,unaff_SS,DAT_10f8_4d88);
  iVar2 = 0;
  if (0 < DAT_10f8_4cbc) {
    puVar1 = (undefined2 *)&DAT_10f8_4b60;
    do {
      INVALIDATERECT(0x2cf0,1,0,0,*puVar1);
      puVar1 = (undefined2 *)((int)puVar1 + 0x11);
      iVar2 = iVar2 + 1;
    } while (iVar2 < DAT_10f8_4cbc);
  }
  return;
}


