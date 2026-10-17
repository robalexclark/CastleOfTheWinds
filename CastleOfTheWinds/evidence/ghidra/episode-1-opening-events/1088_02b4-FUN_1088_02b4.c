// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:02b4; signature and types are provisional.
// Calls: [USER::GETACTIVEWINDOW, FUN_1048_0298, FUN_1060_0000, FUN_1088_035c, FUN_1068_1ce4, USER::MESSAGEBOX, FUN_1040_113e]
// Callers: [FUN_1088_0b70]

void __cdecl16far FUN_1088_02b4(void)

{
  undefined2 uVar1;
  int iVar2;
  int unaff_BP;
  undefined2 unaff_SS;
  undefined1 local_a4 [80];
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (DAT_10f8_0508 == 0) {
    FUN_1060_0000(local_54,0x259);
    FUN_1060_0000(local_a4,0x25a);
    uVar1 = GETACTIVEWINDOW(0x1060);
    iVar2 = MESSAGEBOX(0x2cf0,4,local_54,unaff_SS,local_a4,unaff_SS);
    if (iVar2 == 6) {
      FUN_1088_035c(uVar1);
      FUN_1060_0000(local_a4,0x25b);
      uVar1 = GETACTIVEWINDOW(0x1060);
      MESSAGEBOX(0x2cf0,0,local_54,unaff_SS,local_a4,unaff_SS);
      FUN_1068_1ce4(uVar1);
    }
  }
  else {
    FUN_1048_0298(0,0x2b5);
  }
  DAT_10f8_032c = FUN_1040_113e(DAT_10f8_4d1f,DAT_10f8_4d1e);
  return;
}


