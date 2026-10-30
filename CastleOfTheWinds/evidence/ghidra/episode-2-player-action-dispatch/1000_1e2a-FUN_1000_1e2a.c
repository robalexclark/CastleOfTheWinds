// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:1e2a; signature and types are provisional.
// Calls: [USER::PEEKMESSAGE]
// Callers: [FUN_1068_070a, FUN_1008_337a, FUN_1040_0bb6]

void __cdecl16far FUN_1000_1e2a(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_16 [18];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  do {
    iVar1 = PEEKMESSAGE(unaff_CS,1,0x108,0x100,0,local_16,unaff_SS);
    unaff_CS = 0x32f0;
  } while (iVar1 != 0);
  do {
    iVar1 = PEEKMESSAGE(0x32f0,1,0x209,0x200,0,local_16,unaff_SS);
  } while (iVar1 != 0);
  return;
}


