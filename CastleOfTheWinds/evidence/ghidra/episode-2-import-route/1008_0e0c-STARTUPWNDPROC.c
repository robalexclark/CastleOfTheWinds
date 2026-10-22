// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1008:0e0c; signature and types are provisional.
// Calls: [KERNEL::FREEPROCINSTANCE, GDI::GETSTOCKOBJECT, USER::GETCLIENTRECT, USER::GETWINDOWLONG, USER::SETWINDOWLONG, USER::SETFOCUS, FUN_1000_1da2, USER::DEFWINDOWPROC, USER::CREATEWINDOW, USER::GETDLGITEM, USER::POSTMESSAGE, KERNEL::MAKEPROCINSTANCE, FUN_1008_1328, USER::MOVEWINDOW]
// Callers: []

void __stdcall16far
STARTUPWNDPROC(undefined2 param_1,int param_2,int param_3,uint param_4,undefined2 param_5)

{
  undefined2 uVar1;
  undefined2 uVar2;
  uint uVar3;
  undefined2 uVar4;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined4 uVar5;
  undefined1 local_10 [4];
  int local_c;
  int local_a;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_4 == 7) {
    uVar4 = GETDLGITEM(unaff_CS,1);
    SETFOCUS(0x32f0,uVar4,param_5);
    return;
  }
  if (param_4 < 8) {
    if (param_4 == 1) {
      uVar4 = 0x1008;
      uVar5 = MAKEPROCINSTANCE(unaff_CS,DAT_10d8_3d38,0x1168);
      local_6 = (undefined2)((ulong)uVar5 >> 0x10);
      uVar1 = (undefined2)uVar5;
      uVar2 = CREATEWINDOW(0x32f0,0,0,DAT_10d8_3d38,1,param_5,10,10,0,0,1,0x5000,0x114d,0x32f0,0x126
                           ,0x10d8,uVar4);
      uVar5 = GETWINDOWLONG(0x32f0,0xfffc);
      uVar4 = local_6;
      DAT_10d8_4d64 = (undefined2)((ulong)uVar5 >> 0x10);
      DAT_10d8_4d62 = (undefined2)uVar5;
      SETWINDOWLONG(0x32f0,uVar1,local_6,0xfffc);
      uVar2 = CREATEWINDOW(0x32f0,0,0,DAT_10d8_3d38,2,param_5,10,10,0,0,0,0x5000,0x113c,0x32f0,0x126
                           ,0x10d8,uVar2);
      SETWINDOWLONG(0x32f0,uVar1,uVar4,0xfffc);
      CREATEWINDOW(0x32f0,0,0,DAT_10d8_3d38,3,param_5,10,10,0,0,0,0x5000,0x115d,0x32f0,0x126,0x10d8,
                   uVar2);
      SETWINDOWLONG(0x32f0,uVar1,uVar4,0xfffc);
      return;
    }
    if (param_4 == 2) {
      GETDLGITEM(unaff_CS,1);
      uVar5 = GETWINDOWLONG(0x32f0,0xfffc);
      local_6 = (undefined2)((ulong)uVar5 >> 0x10);
      GETDLGITEM(0x32f0,1);
      SETWINDOWLONG(0x32f0,DAT_10d8_4d62,DAT_10d8_4d64,0xfffc);
      GETDLGITEM(0x32f0,2);
      SETWINDOWLONG(0x32f0,DAT_10d8_4d62,DAT_10d8_4d64,0xfffc);
      GETDLGITEM(0x32f0,3);
      SETWINDOWLONG(0x32f0,DAT_10d8_4d62,DAT_10d8_4d64,0xfffc);
      FREEPROCINSTANCE(0x32f0,(int)uVar5);
      return;
    }
    if (param_4 == 5) {
      GETCLIENTRECT(unaff_CS,local_10,unaff_SS);
      uVar3 = (uint)(DAT_10d8_4238 * -0x46 + local_c) >> 1;
      GETDLGITEM(0x32f0,1);
      MOVEWINDOW(0x32f0,1,(uint)(DAT_10d8_423a * 3) >> 1,DAT_10d8_4238 * 0x14,
                 -(DAT_10d8_423a * 2 - local_a),uVar3);
      GETDLGITEM(0x32f0,2);
      MOVEWINDOW(0x32f0,1,(uint)(DAT_10d8_423a * 3) >> 1,DAT_10d8_4238 * 0x14,
                 -(DAT_10d8_423a * 2 - local_a),DAT_10d8_4238 * 0x19 + uVar3);
      GETDLGITEM(0x32f0,3);
      MOVEWINDOW(0x32f0,1,(uint)(DAT_10d8_423a * 3) >> 1,DAT_10d8_4238 * 0x14,
                 -(DAT_10d8_423a * 2 - local_a),uVar3 + DAT_10d8_4238 * 0x32);
      return;
    }
  }
  else {
    if (param_4 == 0xf) {
      FUN_1008_1328(param_5);
      return;
    }
    if (param_4 == 0x19) {
      if (param_2 == 3) {
        GETSTOCKOBJECT();
        return;
      }
    }
    else if (param_4 == 0x111) {
      if (param_3 == 1) {
        uVar4 = 0x75;
      }
      else {
        if (param_3 != 2) {
          if (param_3 != 3) {
            return;
          }
          FUN_1000_1da2(0x109,0,1);
          return;
        }
        uVar4 = 0x74;
      }
      POSTMESSAGE(unaff_CS,0,0,uVar4,0x111);
      POSTMESSAGE(0x32f0,0,0,0,0x10);
      return;
    }
  }
  DEFWINDOWPROC(unaff_CS,param_1,param_2,param_3,param_4);
  return;
}


