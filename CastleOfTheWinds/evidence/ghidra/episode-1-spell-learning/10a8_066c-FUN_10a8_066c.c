// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:066c; signature and types are provisional.
// Calls: [USER::SENDDLGITEMMESSAGE, FUN_1060_0000]
// Callers: [LEARNSPELLDLGPROC]

void __stdcall16far FUN_10a8_066c(void)

{
  int unaff_BP;
  undefined2 *puVar1;
  int iVar2;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_106 [257];
  byte local_5;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_5 = (byte)(DAT_10f8_4d04 >> 1);
  if (local_5 == 0) {
    local_5 = 1;
  }
  puVar1 = (undefined2 *)&DAT_10f8_063a;
  iVar2 = 0;
  do {
    if (local_5 < *(byte *)(puVar1 + 1)) break;
    if (*(char *)(puVar1 + 2) == -1) {
      FUN_1060_0000(local_106,*puVar1);
      unaff_CS = 0x2cf0;
      SENDDLGITEMMESSAGE(0x1060,local_106,unaff_SS,0,0x401,0xae);
    }
    puVar1 = puVar1 + 6;
    iVar2 = iVar2 + 1;
  } while (iVar2 < 0x20);
  SENDDLGITEMMESSAGE(unaff_CS,0,0,0,0x407,0xae);
  return;
}


