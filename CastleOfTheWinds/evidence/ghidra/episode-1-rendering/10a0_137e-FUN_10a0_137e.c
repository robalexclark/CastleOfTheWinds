// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:137e; signature and types are provisional.
// Calls: [USER::CLIENTTOSCREEN, GDI::UNREALIZEOBJECT, GDI::SETBRUSHORG]
// Callers: [FUN_10a0_03aa, FUN_10a0_13de]

void __stdcall16far FUN_10a0_137e(void)

{
  int unaff_BP;
  undefined2 *puVar1;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  puVar1 = (undefined2 *)&DAT_10f8_3d00;
  do {
    UNREALIZEOBJECT(unaff_CS,*puVar1);
    puVar1 = puVar1 + 1;
    unaff_CS = 0x2cf0;
  } while (puVar1 < (undefined2 *)&DAT_10f8_3d26);
  local_6 = 0;
  local_8 = 0;
  CLIENTTOSCREEN(0x2cf0,&local_8,unaff_SS);
  SETBRUSHORG(0x2cf0,local_6 % 8,local_8 % 8);
  DAT_10f8_05b4 = 0;
  return;
}


