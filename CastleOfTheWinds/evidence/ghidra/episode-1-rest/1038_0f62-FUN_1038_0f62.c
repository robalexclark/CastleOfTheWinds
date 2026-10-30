// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1038:0f62; signature and types are provisional.
// Calls: [FUN_1038_1000, FUN_1048_057e, FUN_1058_0bb0, FUN_1048_0298, USER::UPDATEWINDOW, USER::PEEKMESSAGE]
// Callers: [FUN_1038_04a4]

void __cdecl16far FUN_1038_0f62(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 uVar2;
  undefined2 unaff_SS;
  undefined1 local_16 [18];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  while (DAT_10f8_4cfc < DAT_10f8_4cfe) {
    uVar2 = 0x1058;
    iVar1 = FUN_1058_0bb0(1,0x32);
    if (iVar1 == 0) break;
    if (DAT_10f8_4cfc % 5 == 0) {
      FUN_1048_057e(0);
      uVar2 = 0x2cf0;
      UPDATEWINDOW(0x1048,DAT_10f8_4bea);
    }
    iVar1 = FUN_1038_1000();
    if (((iVar1 != 0) || (iVar1 = PEEKMESSAGE(uVar2,0,0x100,0x100,0,local_16,unaff_SS), iVar1 != 0))
       || (iVar1 = PEEKMESSAGE(0x2cf0,0,0x209,0x201,0,local_16,unaff_SS), iVar1 != 0))
    goto LAB_1038_0feb;
  }
  if (DAT_10f8_4cfe <= DAT_10f8_4cfc) {
    return;
  }
LAB_1038_0feb:
  FUN_1048_0298(0,0x27f);
  return;
}


