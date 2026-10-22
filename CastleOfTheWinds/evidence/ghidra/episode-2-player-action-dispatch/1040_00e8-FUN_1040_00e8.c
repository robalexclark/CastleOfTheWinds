// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:00e8; signature and types are provisional.
// Calls: [USER::GETDC, GDI::SETWINDOWEXT, GDI::SETMAPMODE, USER::RELEASEDC, GDI::SETVIEWPORTEXT, USER::GETCURSORPOS, USER::SCREENTOCLIENT, GDI::DPTOLP]
// Callers: [ZOOMWNDPROC, FUN_1020_04a4]

undefined2 __stdcall16far FUN_1040_00e8(int *param_1,int *param_2)

{
  undefined2 uVar1;
  uint uVar2;
  int unaff_BP;
  undefined2 unaff_SS;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  GETCURSORPOS();
  uVar1 = DAT_10d8_3d8a;
  SCREENTOCLIENT(0x32f0,&local_8,unaff_SS);
  if (((((int)local_8 < 0) || (DAT_10d8_422e <= (int)local_8)) || ((int)local_6 < 0)) ||
     (DAT_10d8_4230 <= (int)local_6)) {
    uVar1 = 0;
  }
  else {
    uVar1 = GETDC(0x32f0,DAT_10d8_3d8a,uVar1);
    SETMAPMODE(0x32f0,8);
    SETWINDOWEXT(0x32f0,DAT_10d8_0388 << 5,DAT_10d8_038a << 5);
    SETVIEWPORTEXT(0x32f0,DAT_10d8_4230,DAT_10d8_422e);
    DPTOLP(0x32f0,1,&local_8,unaff_SS);
    RELEASEDC(0x32f0,uVar1);
    uVar2 = (int)local_6 >> 0xf;
    *param_2 = ((int)((local_6 ^ uVar2) - uVar2) >> 5 ^ uVar2) - uVar2;
    uVar2 = (int)local_8 >> 0xf;
    *param_1 = ((int)((local_8 ^ uVar2) - uVar2) >> 5 ^ uVar2) - uVar2;
    uVar1 = 1;
  }
  return uVar1;
}


