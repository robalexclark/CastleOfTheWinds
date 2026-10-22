// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:238c; signature and types are provisional.
// Calls: [FUN_1048_0000, USER::SETWINDOWTEXT, FUN_10c8_1b84]
// Callers: [FUN_1000_1e7a, WNDPROC]

void __stdcall16far FUN_1000_238c(int param_1)

{
  char *pcVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  char local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_1 == 0) {
    if (DAT_10d8_4fce == '\x02') {
      FUN_10c8_1b84();
      return;
    }
    unaff_CS = 0x1048;
    FUN_1048_0000(local_54,0x157);
    pcVar1 = local_54;
  }
  else {
    pcVar1 = (char *)s_Castle_10d8_00b8;
  }
  SETWINDOWTEXT(unaff_CS,pcVar1);
  return;
}


