// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:0a06; signature and types are provisional.
// Calls: [USER::SETWINDOWWORD, USER::GETWINDOWWORD, USER::SETSCROLLPOS, USER::GETCLIENTRECT, USER::SETSCROLLRANGE]
// Callers: [FUN_10c8_0958, FUN_10d0_0298, FUN_10c8_0ed2, FUN_10c8_0df2]

void __stdcall16far FUN_10c8_0a06(int param_1)

{
  int iVar1;
  int unaff_BP;
  int iVar2;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined1 local_12 [6];
  int local_c;
  int local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar1 = GETWINDOWWORD(unaff_CS,0);
  iVar1 = iVar1 * 0x11;
  local_6 = 0;
  local_8 = 1;
  local_a = GETWINDOWWORD(0x32f0,2);
  GETCLIENTRECT(0x32f0,local_12,unaff_SS);
  iVar2 = local_6;
  if (*(int *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar1) != 0) {
    local_8 = local_c / 0x50;
    if (local_8 < 1) {
      local_8 = 1;
    }
    local_6 = (((uint)*(byte *)(iVar1 + 0x4c70) +
               *(int *)(*(int *)*(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar1) + 0x24))
              - 1) / (uint)*(byte *)(iVar1 + 0x4c70) - local_8;
    iVar2 = local_6;
    if (local_6 < 0) {
      iVar2 = 0;
    }
  }
  SETSCROLLRANGE(0x32f0,local_a <= iVar2,iVar2,0,1);
  if (((param_1 == 0) || (*(int *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar1) == 0)) ||
     (DAT_10d8_04d2 == -1)) {
    if (local_a <= iVar2) goto LAB_10c8_0afa;
    SETWINDOWWORD(0x32f0,iVar2,2);
    iVar1 = iVar2;
  }
  else {
    SETWINDOWWORD(0x32f0,0,2);
    iVar1 = 0;
  }
  SETSCROLLPOS(0x32f0,1,iVar1,1);
LAB_10c8_0afa:
  SETWINDOWWORD(0x32f0,iVar2,4);
  SETWINDOWWORD(0x32f0,local_8,6);
  return;
}


