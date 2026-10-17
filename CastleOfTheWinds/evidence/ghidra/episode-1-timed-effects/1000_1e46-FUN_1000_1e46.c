// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:1e46; signature and types are provisional.
// Calls: [USER::PEEKMESSAGE]
// Callers: [FUN_1080_070a, FUN_1058_0bb0, FUN_1008_336c]

void __cdecl16far FUN_1000_1e46(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_16 [18];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  do {
    iVar1 = PEEKMESSAGE(unaff_CS,1,0x108,0x100,0,local_16,unaff_SS);
    unaff_CS = 0x2cf0;
  } while (iVar1 != 0);
  do {
    iVar1 = PEEKMESSAGE(0x2cf0,1,0x209,0x200,0,local_16,unaff_SS);
  } while (iVar1 != 0);
  return;
}


