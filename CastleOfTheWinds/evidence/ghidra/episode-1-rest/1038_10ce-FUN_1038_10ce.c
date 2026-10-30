// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1038:10ce; signature and types are provisional.
// Calls: [FUN_1048_057e, FUN_1058_0bb0, FUN_1048_0298, USER::UPDATEWINDOW, USER::PEEKMESSAGE]
// Callers: [FUN_1038_04a4]

void __cdecl16far FUN_1038_10ce(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 unaff_SS;
  undefined1 local_16 [18];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  DAT_10f8_4eb7 = DAT_10f8_4eb7 | 0x40;
  while ((DAT_10f8_4d00 < DAT_10f8_4d02 && (iVar1 = FUN_1058_0bb0(1,600), iVar1 != 0))) {
    FUN_1048_057e(1);
    UPDATEWINDOW(0x1048,DAT_10f8_4bea);
    iVar1 = PEEKMESSAGE(0x2cf0,0,0x100,0x100,0,local_16,unaff_SS);
    if ((iVar1 != 0) || (iVar1 = PEEKMESSAGE(0x2cf0,0,0x209,0x201,0,local_16,unaff_SS), iVar1 != 0))
    goto LAB_1038_1149;
  }
  if (DAT_10f8_4d02 <= DAT_10f8_4d00) goto LAB_1038_1155;
LAB_1038_1149:
  FUN_1048_0298(0,0x27f);
LAB_1038_1155:
  DAT_10f8_4eb7 = DAT_10f8_4eb7 & 0xbf;
  return;
}


