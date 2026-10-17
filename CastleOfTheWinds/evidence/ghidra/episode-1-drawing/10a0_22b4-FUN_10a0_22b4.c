// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:22b4; signature and types are provisional.
// Calls: [USER::SETRECT, GDI::UNREALIZEOBJECT, USER::CLIENTTOSCREEN, USER::FILLRECT, GDI::DPTOLP, USER::OFFSETRECT, GDI::LPTODP, GDI::SETBRUSHORG]
// Callers: [FUN_10a0_08c4]

void __stdcall16far FUN_10a0_22b4(int param_1,int param_2,int param_3)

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
  uStack_4 = 0x10f8;
  iVar1 = *(int *)(param_1 * 2 + 0x4e28);
  if (iVar1 != 0) {
    if ((param_1 == 0xd) || (param_1 == 0xe)) {
      SETRECT(unaff_CS,param_2 + 0x20,param_3 + 0x20,param_2,param_3,&local_10);
    }
    else {
      SETRECT(unaff_CS,8,8,0,0,&local_10);
      DPTOLP(0x2cf0,2,&local_10,unaff_SS);
      OFFSETRECT(0x2cf0,param_2 + DAT_10f8_4150,param_3 + DAT_10f8_414e,&local_10);
      UNREALIZEOBJECT(0x2cf0,iVar1);
      local_8 = local_10;
      local_6 = local_e;
      LPTODP(0x2cf0,1,&local_8,unaff_SS);
      CLIENTTOSCREEN(0x2cf0,&local_8,unaff_SS);
      SETBRUSHORG(0x2cf0,local_6 % 8,local_8 % 8);
    }
    FILLRECT(0x2cf0,iVar1,&local_10,unaff_SS);
  }
  return;
}


