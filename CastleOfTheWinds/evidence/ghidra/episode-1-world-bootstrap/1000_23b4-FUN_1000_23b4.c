// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:23b4; signature and types are provisional.
// Calls: [FUN_1020_1b86, FUN_1060_0000, USER::SETWINDOWTEXT]
// Callers: [WNDPROC, FUN_1000_1e96]

void __stdcall16far FUN_1000_23b4(int param_1)

{
  char *pcVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  char local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (param_1 == 0) {
    if (DAT_10f8_4eb6 == '\x02') {
      FUN_1020_1b86();
      return;
    }
    unaff_CS = 0x1060;
    FUN_1060_0000(local_54,0x157);
    pcVar1 = local_54;
  }
  else {
    pcVar1 = (char *)s_Castle_10f8_00b8;
  }
  SETWINDOWTEXT(unaff_CS,pcVar1);
  return;
}


