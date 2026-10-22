// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1000:1c98; signature and types are provisional.
// Calls: [USER::GETDC, USER::RELEASEDC, USER::SETCAPTURE, USER::SCREENTOCLIENT, FUN_1088_1ca0, USER::SETFOCUS, USER::GETCURSORPOS, USER::SETCURSOR]
// Callers: [STATUSWNDPROC, DESCRIPTIONWNDPROC, WNDPROC]

void __stdcall16far FUN_1000_1c98(undefined2 param_1)

{
  int iVar1;
  undefined2 uVar2;
  
  DAT_10d8_0098 = 3;
  uVar2 = DAT_10d8_4dc6;
  SETFOCUS();
  SETCAPTURE(0x32f0,DAT_10d8_4dc6,uVar2);
  DAT_10d8_4fc4 = DAT_10d8_3d88;
  SETCURSOR(0x32f0,DAT_10d8_3d88);
  GETCURSORPOS(0x32f0,(undefined2 *)&DAT_10d8_4fbc,0x10d8);
  DAT_10d8_009c = param_1;
  uVar2 = DAT_10d8_4dc6;
  SCREENTOCLIENT(0x32f0,(undefined2 *)&DAT_10d8_4fbc,0x10d8);
  iVar1 = GETDC(0x32f0,DAT_10d8_4dc6,uVar2);
  if (iVar1 != 0) {
    FUN_1088_1ca0((undefined2 *)&DAT_10d8_4fbc,iVar1);
    RELEASEDC(0x1088,iVar1);
  }
  return;
}


