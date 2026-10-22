// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:1cb4; signature and types are provisional.
// Calls: [USER::SETCAPTURE, USER::GETDC, USER::RELEASEDC, FUN_10a0_1c4e, USER::SETFOCUS, USER::GETCURSORPOS, USER::SETCURSOR, USER::SCREENTOCLIENT]
// Callers: [STATUSWNDPROC, DESCRIPTIONWNDPROC, WNDPROC]

void __stdcall16far FUN_1000_1cb4(undefined2 param_1)

{
  int iVar1;
  undefined2 uVar2;
  
  DAT_10f8_0098 = 3;
  uVar2 = DAT_10f8_4cc0;
  SETFOCUS();
  SETCAPTURE(0x2cf0,DAT_10f8_4cc0,uVar2);
  DAT_10f8_4eac = DAT_10f8_3d78;
  SETCURSOR(0x2cf0,DAT_10f8_3d78);
  GETCURSORPOS(0x2cf0,(undefined2 *)&DAT_10f8_4ea4,0x10f8);
  DAT_10f8_009c = param_1;
  uVar2 = DAT_10f8_4cc0;
  SCREENTOCLIENT(0x2cf0,(undefined2 *)&DAT_10f8_4ea4,0x10f8);
  iVar1 = GETDC(0x2cf0,DAT_10f8_4cc0,uVar2);
  if (iVar1 != 0) {
    FUN_10a0_1c4e((undefined2 *)&DAT_10f8_4ea4,iVar1);
    RELEASEDC(0x10a0,iVar1);
  }
  return;
}


