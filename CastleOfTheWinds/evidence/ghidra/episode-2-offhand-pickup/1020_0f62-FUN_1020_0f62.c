// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1020:0f62; signature and types are provisional.
// Calls: [FUN_1040_0bb6, FUN_1030_0546, FUN_1020_1000, USER::PEEKMESSAGE, USER::UPDATEWINDOW, FUN_1030_0298]
// Callers: [FUN_1020_04a4]

void __cdecl16far FUN_1020_0f62(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 uVar2;
  undefined2 unaff_SS;
  undefined1 local_16 [18];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  while (DAT_10d8_4e02 < DAT_10d8_4e04) {
    uVar2 = 0x1040;
    iVar1 = FUN_1040_0bb6(1,0x32);
    if (iVar1 == 0) break;
    if (DAT_10d8_4e02 % 5 == 0) {
      FUN_1030_0546(0);
      uVar2 = 0x32f0;
      UPDATEWINDOW(0x1030,DAT_10d8_4cf0);
    }
    iVar1 = FUN_1020_1000();
    if (((iVar1 != 0) || (iVar1 = PEEKMESSAGE(uVar2,0,0x100,0x100,0,local_16,unaff_SS), iVar1 != 0))
       || (iVar1 = PEEKMESSAGE(0x32f0,0,0x209,0x201,0,local_16,unaff_SS), iVar1 != 0))
    goto LAB_1020_0feb;
  }
  if (DAT_10d8_4e04 <= DAT_10d8_4e02) {
    return;
  }
LAB_1020_0feb:
  FUN_1030_0298(0,0x27f);
  return;
}


