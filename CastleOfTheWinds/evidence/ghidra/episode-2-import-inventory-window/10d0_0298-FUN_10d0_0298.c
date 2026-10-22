// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10d0:0298; signature and types are provisional.
// Calls: [USER::UPDATEWINDOW, USER::GETCLIENTRECT, USER::CHANGEMENU, USER::MODIFYMENU, FUN_10c8_0a06, FUN_10c8_1aca, USER::SETWINDOWWORD, USER::GETSYSTEMMENU, USER::CREATEWINDOW, USER::SETWINDOWPOS]
// Callers: [OBJLISTWNDPROC, FUN_10c0_0f7a, INVENTORYWNDPROC]

void __stdcall16far FUN_10d0_0298(int param_1,int *param_2,undefined2 param_3)

{
  int iVar1;
  int iVar2;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined2 uVar3;
  int local_e [2];
  int local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_6 = DAT_10d8_4dc2;
  uVar3 = DAT_10d8_4e8e;
  GETCLIENTRECT(unaff_CS,local_e,unaff_SS);
  local_e[0] = DAT_10d8_078a * 5 + local_e[0];
  local_8 = local_8 / (DAT_10d8_4dc2 + 1);
  iVar1 = CREATEWINDOW(0x32f0,0,0,DAT_10d8_3d38,DAT_10d8_4dc2,DAT_10d8_4e8e,local_8,
                       -(local_e[0] - local_a),local_8 * local_6,local_e[0],0,0x46ec,param_3,0x10d8,
                       0xec,0x10d8,uVar3);
  if (iVar1 != 0) {
    SETWINDOWWORD(0x32f0,0,2);
    iVar2 = local_6 * 0x11;
    *(undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + iVar2) = param_2;
    *(uint *)((undefined1 *)&DAT_10d8_4c71 + iVar2) =
         *(uint *)((undefined1 *)&DAT_10d8_4c71 + iVar2) ^
         (((undefined1 *)&DAT_10d8_4c71)[iVar2] ^ (byte)param_1) & 1;
    if ((param_2 == (int *)0x0) || (*(int *)(*param_2 + 0x24) == 0)) {
      *(undefined2 *)(iVar2 + 0x4c73) = 0xffff;
    }
    else {
      *(undefined2 *)(iVar2 + 0x4c73) = 0;
    }
    GETSYSTEMMENU(0x32f0,0);
    if (param_1 == 0) {
      MODIFYMENU(0x32f0,0x85e,0x10d8,0xf060,0,0xf060);
    }
    else {
      CHANGEMENU(0x32f0,0x200,0,0,0,0xf060);
    }
    FUN_10c8_1aca(local_6);
    FUN_10c8_0a06(0,iVar1);
    iVar2 = iVar1;
    DAT_10d8_0cf0 = iVar1;
    SETWINDOWPOS(0x10c8,0x53,0,0,0,0,0);
    UPDATEWINDOW(0x32f0,iVar1,iVar2);
  }
  return;
}


