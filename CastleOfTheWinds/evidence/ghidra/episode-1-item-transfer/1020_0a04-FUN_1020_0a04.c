// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0a04; signature and types are provisional.
// Calls: [USER::GETWINDOWWORD, USER::SETWINDOWWORD, USER::SETSCROLLPOS, USER::GETCLIENTRECT, USER::SETSCROLLRANGE]
// Callers: [FUN_1020_0ed0, FUN_1020_0df0, FUN_1028_0298, FUN_1020_0956]

void __stdcall16far FUN_1020_0a04(int param_1)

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
  uStack_4 = 0x10f8;
  iVar1 = GETWINDOWWORD(unaff_CS,0);
  iVar1 = iVar1 * 0x11;
  local_6 = 0;
  local_8 = 1;
  local_a = GETWINDOWWORD(0x2cf0,2);
  GETCLIENTRECT(0x2cf0,local_12,unaff_SS);
  iVar2 = local_6;
  if (*(int *)((int)(undefined2 *)&DAT_10f8_4b6f + iVar1) != 0) {
    local_8 = local_c / 0x50;
    if (local_8 < 1) {
      local_8 = 1;
    }
    local_6 = (((uint)*(byte *)(iVar1 + 0x4b6a) +
               *(int *)(*(int *)*(undefined2 *)((int)(undefined2 *)&DAT_10f8_4b6f + iVar1) + 0x24))
              - 1) / (uint)*(byte *)(iVar1 + 0x4b6a) - local_8;
    iVar2 = local_6;
    if (local_6 < 0) {
      iVar2 = 0;
    }
  }
  SETSCROLLRANGE(0x2cf0,local_a <= iVar2,iVar2,0,1);
  if (((param_1 == 0) || (*(int *)((int)(undefined2 *)&DAT_10f8_4b6f + iVar1) == 0)) ||
     (DAT_10f8_05ae == -1)) {
    if (local_a <= iVar2) goto LAB_1020_0af8;
    SETWINDOWWORD(0x2cf0,iVar2,2);
    iVar1 = iVar2;
  }
  else {
    SETWINDOWWORD(0x2cf0,0,2);
    iVar1 = 0;
  }
  SETSCROLLPOS(0x2cf0,1,iVar1,1);
LAB_1020_0af8:
  SETWINDOWWORD(0x2cf0,iVar2,4);
  SETWINDOWWORD(0x2cf0,local_8,6);
  return;
}


