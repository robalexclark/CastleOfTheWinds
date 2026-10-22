// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:13b4; signature and types are provisional.
// Calls: [GDI::UNREALIZEOBJECT, USER::CLIENTTOSCREEN, GDI::SETBRUSHORG]
// Callers: [FUN_1088_1414, FUN_1088_03e0]

void __stdcall16far FUN_1088_13b4(void)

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
  uStack_4 = 0x10d8;
  puVar1 = (undefined2 *)&DAT_10d8_3d10;
  do {
    UNREALIZEOBJECT(unaff_CS,*puVar1);
    puVar1 = puVar1 + 1;
    unaff_CS = 0x32f0;
  } while (puVar1 < (undefined2 *)&DAT_10d8_3d36);
  local_6 = 0;
  local_8 = 0;
  CLIENTTOSCREEN(0x32f0,&local_8,unaff_SS);
  SETBRUSHORG(0x32f0,local_6 % 8,local_8 % 8);
  DAT_10d8_04d8 = 0;
  return;
}


