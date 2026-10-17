// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:1c4a; signature and types are provisional.
// Calls: [FUN_1000_1e96, USER::SETWINDOWLONG, USER::SETWINDOWWORD, FUN_1060_0000, USER::DEFWINDOWPROC, USER::POSTMESSAGE, USER::SETWINDOWTEXT, USER::GETCLIENTRECT, USER::GETWINDOWLONG, USER::SETFOCUS, USER::INVALIDATERECT, USER::BEGINPAINT, KERNEL::GLOBALUNLOCK, KERNEL::LOADRESOURCE, USER::GETDLGITEM, KERNEL::MAKEPROCINSTANCE, USER::GETWINDOWWORD, USER::MOVEWINDOW, USER::DRAWTEXT, USER::ENDPAINT, USER::ENABLEWINDOW, FUN_10b0_0000, FUN_1058_1d72, USER::CREATEWINDOW, KERNEL::FINDRESOURCE, KERNEL::FREEPROCINSTANCE, KERNEL::LOCKRESOURCE, FUN_1088_203c]
// Callers: []

void __stdcall16far
TEXTFILEWNDPROC(undefined2 *param_1,int param_2,uint param_3,undefined1 *param_4)

{
  undefined2 uVar1;
  undefined2 uVar2;
  int iVar3;
  int iVar4;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined4 uVar5;
  long lVar6;
  undefined1 *puVar7;
  undefined1 *puVar8;
  undefined1 *puVar9;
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
  uStack_4 = 0x10f8;
  if (param_3 == 5) {
    GETCLIENTRECT(unaff_CS,local_1c,unaff_SS);
    GETDLGITEM(0x2cf0,1);
    MOVEWINDOW(0x2cf0,0,DAT_10f8_4134 * 3 >> 1,DAT_10f8_4132 * 0x14,-(DAT_10f8_4134 * 2 - local_16),
               (uint)(DAT_10f8_4132 * -0x14 + local_18) >> 1);
    return;
  }
  if (param_3 < 6) {
    if (param_3 == 1) {
      SETWINDOWWORD(unaff_CS,*param_1,0);
      iVar4 = ((undefined2 *)param_1)[1];
      SETWINDOWWORD(0x2cf0,iVar4,2);
      uVar2 = 0x1088;
      local_c = MAKEPROCINSTANCE(0x2cf0,DAT_10f8_3d28,0x1faa);
      if (iVar4 == 1) {
        uVar1 = 0x1fa4;
      }
      else {
        uVar1 = 0x1f9f;
      }
      CREATEWINDOW(0x2cf0,0,0,DAT_10f8_3d28,1,param_4,10,10,0,0,1,0x5000,uVar1,0x2cf0,0x126,0x10f8,
                   uVar2);
      uVar5 = GETWINDOWLONG(0x2cf0,0xfffc);
      DAT_10f8_4c5e = (undefined2)((ulong)uVar5 >> 0x10);
      DAT_10f8_4c5c = (undefined2)uVar5;
      SETWINDOWLONG(0x2cf0,local_c,0xfffc);
      return;
    }
    if (param_3 == 2) {
      GETDLGITEM(unaff_CS,1);
      uVar5 = GETWINDOWLONG(0x2cf0,0xfffc);
      local_6 = (int)((ulong)uVar5 >> 0x10);
      uVar2 = GETDLGITEM(0x2cf0,1);
      SETWINDOWLONG(0x2cf0,DAT_10f8_4c5c,DAT_10f8_4c5e,0xfffc);
      iVar4 = local_6;
      FREEPROCINSTANCE(0x2cf0,(int)uVar5);
      iVar3 = GETWINDOWWORD(0x2cf0,0);
      if (iVar3 != 0xf) {
        return;
      }
      if ((DAT_10f8_4eb7 & 1) != 0) {
        return;
      }
      DAT_10f8_4eb7 = DAT_10f8_4eb7 | 1;
      DAT_10f8_4d1a = DAT_10f8_4d1a | 2;
      do {
        iVar3 = FUN_10b0_0000(param_4,iVar4,uVar2);
        if (iVar3 != 0) break;
        iVar3 = FUN_1058_1d72(0x104,0x157,0x34a,DAT_10f8_4eae);
      } while (iVar3 != 6);
      FUN_1060_0000((undefined2 *)&DAT_10f8_4d8e,0x2a1);
      FUN_1000_1e96(4);
      return;
    }
  }
  else {
    if (param_3 == 7) {
      uVar2 = GETDLGITEM(unaff_CS,1);
      SETFOCUS(0x2cf0,uVar2,param_4);
      return;
    }
    if (param_3 == 0xf) {
      puVar7 = param_4;
      uVar1 = GETWINDOWWORD(unaff_CS,0);
      uVar2 = DAT_10f8_3d28;
      local_6 = FINDRESOURCE(0x2cf0,0x104,0,uVar1,0);
      if (local_6 == 0) {
        return;
      }
      uVar1 = DAT_10f8_3d28;
      local_8 = LOADRESOURCE(0x2cf0,local_6);
      lVar6 = LOCKRESOURCE(0x2cf0,local_8,uVar1,uVar2,puVar7);
      local_c._2_2_ = (undefined2)((ulong)lVar6 >> 0x10);
      if (lVar6 == 0) {
        return;
      }
      FUN_1088_203c(lVar6);
      puVar7 = local_3c;
      local_6 = BEGINPAINT(0x2cf0,puVar7,unaff_SS,param_4);
      if (local_6 != 0) {
        GETCLIENTRECT(0x2cf0,&local_14,unaff_SS);
        local_14 = local_14 + DAT_10f8_4132;
        local_10 = local_10 - DAT_10f8_4132;
        local_12 = local_12 + (DAT_10f8_4134 >> 1);
        local_e = local_e - (DAT_10f8_4134 * 5 >> 1);
        DRAWTEXT(0x2cf0,0x810,&local_14,unaff_SS,0xffff,(int)lVar6,local_c._2_2_);
        ENDPAINT(0x2cf0,local_3c,unaff_SS);
        puVar7 = param_4;
      }
      GLOBALUNLOCK(0x2cf0,local_8,puVar7);
      return;
    }
    if (param_3 == 0x111) {
      if (param_2 != 1) {
        return;
      }
      puVar7 = param_4;
      iVar4 = GETWINDOWWORD(unaff_CS,2);
      if (iVar4 == 1) {
        POSTMESSAGE(0x2cf0,0,0,0,0x10);
        ENABLEWINDOW(0x2cf0,1);
        return;
      }
      puVar9 = param_4;
      SETWINDOWWORD(0x2cf0,iVar4 + -1,2);
      if (iVar4 + -1 == 1) {
        puVar8 = param_4;
        uVar2 = GETDLGITEM(0x2cf0,1);
        SETWINDOWTEXT(0x2cf0,0x1fa4,0x2cf0,uVar2,puVar8,puVar9,puVar7);
      }
      iVar4 = GETWINDOWWORD(0x2cf0,0);
      SETWINDOWWORD(0x2cf0,iVar4 + 1,0);
      INVALIDATERECT(0x2cf0,1,0,0,param_4);
      return;
    }
  }
  DEFWINDOWPROC(unaff_CS,(undefined2 *)param_1,param_1._2_2_,param_2,param_3);
  return;
}


