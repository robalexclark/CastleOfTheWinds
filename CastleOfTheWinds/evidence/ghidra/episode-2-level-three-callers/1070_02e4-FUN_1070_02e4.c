// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:02e4; signature and types are provisional.
// Calls: [FUN_1048_0000, USER::MESSAGEBOX, FUN_1070_038c, FUN_1050_1cfc, FUN_1030_0298, USER::GETACTIVEWINDOW, FUN_1028_1162]
// Callers: [FUN_1070_0c64]

void __cdecl16far FUN_1070_02e4(void)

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
  uStack_4 = 0x10d8;
  if (DAT_10d8_0410 == 0) {
    FUN_1048_0000(local_54,0x259);
    FUN_1048_0000(local_a4,0x25a);
    uVar1 = GETACTIVEWINDOW(0x1048);
    iVar2 = MESSAGEBOX(0x32f0,4,local_54,unaff_SS,local_a4,unaff_SS);
    if (iVar2 == 6) {
      FUN_1070_038c(uVar1);
      FUN_1048_0000(local_a4,0x25b);
      uVar1 = GETACTIVEWINDOW(0x1048);
      MESSAGEBOX(0x32f0,0,local_54,unaff_SS,local_a4,unaff_SS);
      FUN_1050_1cfc(uVar1);
    }
  }
  else {
    FUN_1030_0298(0,0x2b5);
  }
  DAT_10d8_023a = FUN_1028_1162(DAT_10d8_4e25,DAT_10d8_4e24);
  return;
}


