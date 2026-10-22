// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:2406; signature and types are provisional.
// Calls: [FUN_1060_0000, USER::APPENDMENU, USER::ENABLEMENUITEM, USER::DELETEMENU, FUN_10a0_2210]
// Callers: [WNDPROC]

void __stdcall16far FUN_1000_2406(void)

{
  int iVar1;
  int unaff_BP;
  int iVar2;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  bool bVar3;
  undefined2 uVar4;
  undefined1 local_56 [81];
  byte local_5;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar2 = 0;
  local_5 = *(char *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce2);
  ENABLEMENUITEM(unaff_CS,local_5 != '\x12',0xa2);
  ENABLEMENUITEM(0x2cf0,local_5 != '\x13',0xa3);
  iVar1 = FUN_10a0_2210(local_5);
  if (iVar1 == 5) {
    iVar2 = 0x399;
  }
  else if (iVar1 == 9) {
    iVar2 = 0x39a;
  }
  DELETEMENU(0x10a0,0,200);
  if (iVar2 != 0) {
    FUN_1060_0000(local_56,iVar2);
    APPENDMENU(0x1060,local_56,unaff_SS,200,0);
  }
  local_5 = *(byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce4);
  if ((local_5 == 0) || (*(int *)(*(int *)((undefined2 *)&DAT_10f8_4960)[local_5] + 2) == 0)) {
    ENABLEMENUITEM(0x2cf0,1,0xb8);
    uVar4 = 0xa5;
    bVar3 = true;
  }
  else {
    ENABLEMENUITEM(0x2cf0,0,0xa5);
    uVar4 = 0xb8;
    bVar3 = *(int *)(*DAT_10f8_4dea + 0x4e) != 0;
  }
  ENABLEMENUITEM(0x2cf0,bVar3,uVar4);
  return;
}


