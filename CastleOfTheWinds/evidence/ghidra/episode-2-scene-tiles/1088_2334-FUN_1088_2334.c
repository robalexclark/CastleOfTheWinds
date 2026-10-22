// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:2334; signature and types are provisional.
// Calls: [USER::OFFSETRECT, GDI::LPTODP, GDI::UNREALIZEOBJECT, USER::SETRECT, USER::FILLRECT, USER::CLIENTTOSCREEN, GDI::DPTOLP, GDI::SETBRUSHORG]
// Callers: [FUN_1088_08fa]

void __stdcall16far FUN_1088_2334(int param_1,int param_2,int param_3)

{
  int iVar1;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  int local_10;
  int local_e;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar1 = *(int *)(param_1 * 2 + 0x4f28);
  if (iVar1 != 0) {
    if ((param_1 == 0xd) || (param_1 == 0xe)) {
      SETRECT(unaff_CS,param_2 + 0x20,param_3 + 0x20,param_2,param_3,&local_10);
    }
    else {
      SETRECT(unaff_CS,8,8,0,0,&local_10);
      DPTOLP(0x32f0,2,&local_10,unaff_SS);
      OFFSETRECT(0x32f0,param_2 + DAT_10d8_4256,param_3 + DAT_10d8_4254,&local_10);
      UNREALIZEOBJECT(0x32f0,iVar1);
      local_8 = local_10;
      local_6 = local_e;
      LPTODP(0x32f0,1,&local_8,unaff_SS);
      CLIENTTOSCREEN(0x32f0,&local_8,unaff_SS);
      SETBRUSHORG(0x32f0,local_6 % 8,local_8 % 8);
    }
    FILLRECT(0x32f0,iVar1,&local_10,unaff_SS);
  }
  return;
}


