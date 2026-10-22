// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0956; signature and types are provisional.
// Calls: [USER::CLIENTTOSCREEN, USER::GETCLIENTRECT, USER::INTERSECTRECT, FUN_1020_0a04, USER::GETWINDOWWORD]
// Callers: [OBJLISTWNDPROC, FUN_1028_0000, INVENTORYWNDPROC, WNDPROC]

void __stdcall16far FUN_1020_0956(undefined2 param_1)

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
  uStack_4 = 0x10f8;
  iVar1 = GETWINDOWWORD(unaff_CS,0);
  iVar1 = iVar1 * 0x11;
  iVar2 = iVar1 + 0x4b62;
  GETCLIENTRECT(0x2cf0,iVar2,0x10f8);
  iVar3 = *(int *)(iVar1 + 0x4b66) / 0x50;
  if (iVar3 < 1) {
    iVar3 = 1;
  }
  *(undefined1 *)(iVar1 + 0x4b6a) = (char)iVar3;
  CLIENTTOSCREEN(0x2cf0,iVar2,0x10f8);
  CLIENTTOSCREEN(0x2cf0,iVar1 + 0x4b66,0x10f8);
  GETCLIENTRECT(0x2cf0,local_c,unaff_SS);
  CLIENTTOSCREEN(0x2cf0,local_c,unaff_SS);
  CLIENTTOSCREEN(0x2cf0,local_8,unaff_SS);
  INTERSECTRECT(0x2cf0,local_c,unaff_SS,iVar2,0x10f8,iVar2);
  FUN_1020_0a04(0,param_1);
  return;
}


