// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1000:1d32; signature and types are provisional.
// Calls: [USER::RELEASECAPTURE, USER::GETDC, USER::RELEASEDC, FUN_10a0_1c4e, USER::SCREENTOCLIENT, USER::GETCURSORPOS, USER::SETCURSOR, FUN_1000_1ab8]
// Callers: [WNDPROC]

void __stdcall16far FUN_1000_1d32(int param_1)

{
  int iVar1;
  int unaff_BP;
  undefined2 unaff_SS;
  undefined2 uVar2;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  RELEASECAPTURE();
  DAT_10f8_0098 = 0;
  DAT_10f8_4eac = DAT_10f8_3d72;
  SETCURSOR(0x2cf0,DAT_10f8_3d72);
  iVar1 = GETDC(0x2cf0,DAT_10f8_4cc0);
  if (iVar1 != 0) {
    FUN_10a0_1c4e((undefined2 *)&DAT_10f8_4ea4,iVar1);
    RELEASEDC(0x10a0,iVar1);
  }
  if (param_1 == 0) {
    GETCURSORPOS(0x2cf0,&local_8);
    SCREENTOCLIENT(0x2cf0,&local_8,unaff_SS);
    uVar2 = DAT_10f8_413a;
    if (DAT_10f8_009c != 0) {
      uVar2 = local_6;
      local_8 = DAT_10f8_4138;
    }
    FUN_1000_1ab8(uVar2,local_8);
  }
  return;
}


