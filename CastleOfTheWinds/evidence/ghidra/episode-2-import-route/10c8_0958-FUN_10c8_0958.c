// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:0958; signature and types are provisional.
// Calls: [USER::INTERSECTRECT, USER::GETWINDOWWORD, USER::CLIENTTOSCREEN, USER::GETCLIENTRECT, FUN_10c8_0a06]
// Callers: [FUN_10d0_0000, OBJLISTWNDPROC, INVENTORYWNDPROC, WNDPROC]

void __stdcall16far FUN_10c8_0958(undefined2 param_1)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_c [4];
  undefined1 local_8 [4];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar1 = GETWINDOWWORD(unaff_CS,0);
  iVar1 = iVar1 * 0x11;
  iVar2 = iVar1 + 0x4c68;
  GETCLIENTRECT(0x32f0,iVar2,0x10d8);
  iVar3 = *(int *)(iVar1 + 0x4c6c) / 0x50;
  if (iVar3 < 1) {
    iVar3 = 1;
  }
  *(undefined1 *)(iVar1 + 0x4c70) = (char)iVar3;
  CLIENTTOSCREEN(0x32f0,iVar2,0x10d8);
  CLIENTTOSCREEN(0x32f0,iVar1 + 0x4c6c,0x10d8);
  GETCLIENTRECT(0x32f0,local_c,unaff_SS);
  CLIENTTOSCREEN(0x32f0,local_c,unaff_SS);
  CLIENTTOSCREEN(0x32f0,local_8,unaff_SS);
  INTERSECTRECT(0x32f0,local_c,unaff_SS,iVar2,0x10d8,iVar2);
  FUN_10c8_0a06(0,param_1);
  return;
}


