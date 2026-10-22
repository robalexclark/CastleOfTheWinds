// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1020:10ce; signature and types are provisional.
// Calls: [USER::UPDATEWINDOW, USER::PEEKMESSAGE, FUN_1030_0546, FUN_1030_0298, FUN_1040_0bb6]
// Callers: [FUN_1020_04a4]

void __cdecl16far FUN_1020_10ce(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 unaff_SS;
  undefined1 local_16 [18];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  DAT_10d8_4fcf = DAT_10d8_4fcf | 0x40;
  while ((DAT_10d8_4e06 < DAT_10d8_4e08 && (iVar1 = FUN_1040_0bb6(1,600), iVar1 != 0))) {
    FUN_1030_0546(1);
    UPDATEWINDOW(0x1030,DAT_10d8_4cf0);
    iVar1 = PEEKMESSAGE(0x32f0,0,0x100,0x100,0,local_16,unaff_SS);
    if ((iVar1 != 0) || (iVar1 = PEEKMESSAGE(0x32f0,0,0x209,0x201,0,local_16,unaff_SS), iVar1 != 0))
    goto LAB_1020_1149;
  }
  if (DAT_10d8_4e08 <= DAT_10d8_4e06) goto LAB_1020_1155;
LAB_1020_1149:
  FUN_1030_0298(0,0x27f);
LAB_1020_1155:
  DAT_10d8_4fcf = DAT_10d8_4fcf & 0xbf;
  return;
}


