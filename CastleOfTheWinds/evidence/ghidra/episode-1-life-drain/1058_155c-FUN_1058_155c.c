// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:155c; signature and types are provisional.
// Calls: [FUN_1060_4d72, FUN_1048_00ca, FUN_1048_057e, FUN_10a8_3914, FUN_1058_0314, FUN_1000_1e96]
// Callers: [FUN_1058_14f8]

void __cdecl16far FUN_1058_155c(void)

{
  int iVar1;
  int iVar2;
  uint uVar3;
  undefined2 uVar4;
  uint uVar5;
  int unaff_BP;
  undefined1 local_106 [256];
  int local_6;
  undefined2 uStack_4;
  int iStack_2;

  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar1 = FUN_1058_0314(5);
  iVar1 = iVar1 + 4;
  iVar2 = FUN_1058_0314(4);
  iVar2 = iVar2 + 1;
  if (0x38 < DAT_10f8_4cee) {
    uVar3 = (int)DAT_10f8_4cee - 0x38;
    uVar5 = (int)uVar3 >> 0xf;
    iVar1 = iVar1 + (((int)((uVar3 ^ uVar5) - uVar5) >> 2 ^ uVar5) - uVar5);
  }
  local_6 = (int)DAT_10f8_4ced;
  if (0x40 < local_6) {
    uVar3 = (int)(local_6 - 0x40U) >> 0xf;
    iVar2 = iVar2 + (((int)((local_6 - 0x40U ^ uVar3) - uVar3) >> 2 ^ uVar3) - uVar3);
  }
  DAT_10f8_4cfc = DAT_10f8_4cfc - iVar1;
  DAT_10f8_4cfe = DAT_10f8_4cfe - iVar1;
  DAT_10f8_4d02 = DAT_10f8_4d02 - iVar2;
  DAT_10f8_4d00 = DAT_10f8_4d00 - iVar2;
  DAT_10f8_4d04 = DAT_10f8_4d04 + -1;
  FUN_1048_057e(0);
  FUN_1048_057e(1);
  uVar4 = FUN_1060_4d72(0,0,0,0,DAT_10f8_4d04,0x2f,local_106);
  FUN_1048_00ca(1,uVar4);
  FUN_10a8_3914();
  if (DAT_10f8_4cfc < 1) {
    FUN_1000_1e96(4);
  }
  return;
}
