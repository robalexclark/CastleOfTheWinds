// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:1d1a; signature and types are provisional.
// Calls: [USER::MOVEWINDOW, USER::SETWINDOWLONG, USER::SETWINDOWWORD, USER::GETCLIENTRECT, USER::DEFWINDOWPROC, USER::SETWINDOWTEXT, USER::SETFOCUS, USER::GETWINDOWLONG, KERNEL::LOADRESOURCE, USER::ENDPAINT, USER::ENABLEWINDOW, FUN_1070_20ea, USER::GETDLGITEM, KERNEL::MAKEPROCINSTANCE, USER::GETWINDOWWORD, KERNEL::FINDRESOURCE, KERNEL::GLOBALUNLOCK, USER::POSTMESSAGE, USER::INVALIDATERECT, FUN_1048_0000, FUN_1000_1e7a, USER::CREATEWINDOW, KERNEL::LOCKRESOURCE, KERNEL::FREEPROCINSTANCE, USER::BEGINPAINT, USER::DRAWTEXT]
// Callers: []

void __stdcall16far
TEXTFILEWNDPROC(undefined2 *param_1,int param_2,uint param_3,undefined1 *param_4)

{
  undefined2 uVar1;
  int iVar2;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined4 uVar3;
  long lVar4;
  undefined1 *puVar5;
  undefined2 uVar6;
  undefined1 *puVar7;
  undefined1 *puVar8;
  undefined1 local_3c [32];
  undefined1 local_1c [4];
  int local_18;
  int local_16;
  int local_14;
  int local_12;
  int local_10;
  int local_e;
  undefined4 local_c;
  undefined2 local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_3 == 5) {
    GETCLIENTRECT(unaff_CS,local_1c,unaff_SS);
    GETDLGITEM(0x32f0,1);
    MOVEWINDOW(0x32f0,0,DAT_10d8_423a * 3 >> 1,DAT_10d8_4238 * 0x14,-(DAT_10d8_423a * 2 - local_16),
               (uint)(DAT_10d8_4238 * -0x14 + local_18) >> 1);
    return;
  }
  if (param_3 < 6) {
    if (param_3 == 1) {
      SETWINDOWWORD(unaff_CS,*param_1,0);
      iVar2 = ((undefined2 *)param_1)[1];
      SETWINDOWWORD(0x32f0,iVar2,2);
      uVar6 = 0x1070;
      local_c = MAKEPROCINSTANCE(0x32f0,DAT_10d8_3d38,0x2058);
      if (iVar2 == 1) {
        uVar1 = 0x2052;
      }
      else {
        uVar1 = 0x204d;
      }
      CREATEWINDOW(0x32f0,0,0,DAT_10d8_3d38,1,param_4,10,10,0,0,1,0x5000,uVar1,0x32f0,0x126,0x10d8,
                   uVar6);
      uVar3 = GETWINDOWLONG(0x32f0,0xfffc);
      DAT_10d8_4d64 = (undefined2)((ulong)uVar3 >> 0x10);
      DAT_10d8_4d62 = (undefined2)uVar3;
      SETWINDOWLONG(0x32f0,local_c,0xfffc);
      return;
    }
    if (param_3 == 2) {
      GETDLGITEM(unaff_CS,1);
      uVar3 = GETWINDOWLONG(0x32f0,0xfffc);
      local_6 = (int)((ulong)uVar3 >> 0x10);
      GETDLGITEM(0x32f0,1);
      SETWINDOWLONG(0x32f0,DAT_10d8_4d62,DAT_10d8_4d64,0xfffc);
      FREEPROCINSTANCE(0x32f0,(int)uVar3);
      iVar2 = GETWINDOWWORD(0x32f0,0);
      if (iVar2 != 0x1a) {
        return;
      }
      if ((DAT_10d8_4fcf & 1) != 0) {
        return;
      }
      FUN_1048_0000((undefined2 *)&DAT_10d8_4e94,0x2a1);
      DAT_10d8_4e20 = DAT_10d8_4e20 | 2;
      DAT_10d8_4fcf = DAT_10d8_4fcf | 1;
      FUN_1000_1e7a(4);
      return;
    }
  }
  else {
    if (param_3 == 7) {
      uVar6 = GETDLGITEM(unaff_CS,1);
      SETFOCUS(0x32f0,uVar6,param_4);
      return;
    }
    if (param_3 == 0xf) {
      puVar5 = param_4;
      uVar1 = GETWINDOWWORD(unaff_CS,0);
      uVar6 = DAT_10d8_3d38;
      local_6 = FINDRESOURCE(0x32f0,0x104,0,uVar1,0);
      if (local_6 == 0) {
        return;
      }
      uVar1 = DAT_10d8_3d38;
      local_8 = LOADRESOURCE(0x32f0,local_6);
      lVar4 = LOCKRESOURCE(0x32f0,local_8,uVar1,uVar6,puVar5);
      local_c._2_2_ = (undefined2)((ulong)lVar4 >> 0x10);
      if (lVar4 == 0) {
        return;
      }
      FUN_1070_20ea(lVar4);
      puVar5 = local_3c;
      local_6 = BEGINPAINT(0x32f0,puVar5,unaff_SS,param_4);
      if (local_6 != 0) {
        GETCLIENTRECT(0x32f0,&local_14,unaff_SS);
        local_14 = local_14 + DAT_10d8_4238;
        local_10 = local_10 - DAT_10d8_4238;
        local_12 = local_12 + (DAT_10d8_423a >> 1);
        local_e = local_e - (DAT_10d8_423a * 5 >> 1);
        DRAWTEXT(0x32f0,0x810,&local_14,unaff_SS,0xffff,(int)lVar4,local_c._2_2_);
        ENDPAINT(0x32f0,local_3c,unaff_SS);
        puVar5 = param_4;
      }
      GLOBALUNLOCK(0x32f0,local_8,puVar5);
      return;
    }
    if (param_3 == 0x111) {
      if (param_2 != 1) {
        return;
      }
      puVar5 = param_4;
      iVar2 = GETWINDOWWORD(unaff_CS,2);
      if (iVar2 == 1) {
        POSTMESSAGE(0x32f0,0,0,0,0x10);
        ENABLEWINDOW(0x32f0,1);
        return;
      }
      puVar8 = param_4;
      SETWINDOWWORD(0x32f0,iVar2 + -1,2);
      if (iVar2 + -1 == 1) {
        puVar7 = param_4;
        uVar6 = GETDLGITEM(0x32f0,1);
        SETWINDOWTEXT(0x32f0,0x2052,0x32f0,uVar6,puVar7,puVar8,puVar5);
      }
      iVar2 = GETWINDOWWORD(0x32f0,0);
      SETWINDOWWORD(0x32f0,iVar2 + 1,0);
      INVALIDATERECT(0x32f0,1,0,0,param_4);
      return;
    }
  }
  DEFWINDOWPROC(unaff_CS,(undefined2 *)param_1,param_1._2_2_,param_2,param_3);
  return;
}


