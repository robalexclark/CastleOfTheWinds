// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:23de; signature and types are provisional.
// Calls: [USER::APPENDMENU, USER::DELETEMENU, FUN_1048_0000, USER::ENABLEMENUITEM, FUN_1088_2290]
// Callers: [WNDPROC]

void __stdcall16far FUN_1000_23de(void)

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
  uStack_4 = 0x10d8;
  iVar2 = 0;
  local_5 = *(char *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf2);
  ENABLEMENUITEM(unaff_CS,local_5 != '\x12',0xa2);
  ENABLEMENUITEM(0x32f0,local_5 != '\x13',0xa3);
  iVar1 = FUN_1088_2290(local_5);
  if (iVar1 == 5) {
    iVar2 = 0x399;
  }
  else if (iVar1 == 9) {
    iVar2 = 0x39a;
  }
  DELETEMENU(0x1088,0,200);
  if (iVar2 != 0) {
    FUN_1048_0000(local_56,iVar2);
    APPENDMENU(0x1048,local_56,unaff_SS,200,0);
  }
  local_5 = *(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf4);
  if ((local_5 == 0) || (*(int *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[local_5] + 2) == 0)) {
    ENABLEMENUITEM(0x32f0,1,0xb8);
    uVar4 = 0xa5;
    bVar3 = true;
  }
  else {
    ENABLEMENUITEM(0x32f0,0,0xa5);
    uVar4 = 0xb8;
    bVar3 = *(int *)(*DAT_10d8_4ef0 + 0x4e) != 0;
  }
  ENABLEMENUITEM(0x32f0,bVar3,uVar4);
  return;
}


