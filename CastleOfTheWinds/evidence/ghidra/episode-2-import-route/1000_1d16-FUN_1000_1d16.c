// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:1d16; signature and types are provisional.
// Calls: [USER::GETDC, USER::RELEASEDC, USER::SCREENTOCLIENT, FUN_1088_1ca0, USER::RELEASECAPTURE, USER::GETCURSORPOS, USER::SETCURSOR, FUN_1000_1a9c]
// Callers: [WNDPROC]

void __stdcall16far FUN_1000_1d16(int param_1)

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
  uStack_4 = 0x10d8;
  RELEASECAPTURE();
  DAT_10d8_0098 = 0;
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  SETCURSOR(0x32f0,DAT_10d8_3d82);
  iVar1 = GETDC(0x32f0,DAT_10d8_4dc6);
  if (iVar1 != 0) {
    FUN_1088_1ca0((undefined2 *)&DAT_10d8_4fbc,iVar1);
    RELEASEDC(0x1088,iVar1);
  }
  if (param_1 == 0) {
    GETCURSORPOS(0x32f0,&local_8);
    SCREENTOCLIENT(0x32f0,&local_8,unaff_SS);
    uVar2 = DAT_10d8_4240;
    if (DAT_10d8_009c != 0) {
      uVar2 = local_6;
      local_8 = DAT_10d8_423e;
    }
    FUN_1000_1a9c(uVar2,local_8);
  }
  return;
}


