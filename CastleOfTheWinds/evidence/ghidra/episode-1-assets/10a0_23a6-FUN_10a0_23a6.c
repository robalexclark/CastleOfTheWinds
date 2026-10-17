// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:23a6; signature and types are provisional.
// Calls: [GDI::UNREALIZEOBJECT, USER::CLIENTTOSCREEN, GDI::MOVETO, GDI::LPTODP, GDI::GETSTOCKOBJECT, GDI::LINETO, GDI::SELECTOBJECT, USER::SETRECT, GDI::SETBRUSHORG, USER::FILLRECT]
// Callers: [FUN_10a0_08c4]

int __stdcall16far FUN_10a0_23a6(byte *param_1,int param_2,int param_3,int *param_4)

{
  undefined2 uVar1;
  int iVar2;
  int iVar3;
  int unaff_BP;
  int *unaff_SS;
  int *piVar4;
  int *piVar5;
  int *piVar6;
  undefined2 uVar7;
  int local_10;
  int local_e;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar3 = (uint)*param_1 * 4;
  piVar6 = unaff_SS;
  piVar4 = unaff_SS;
  switch(*(byte *)(iVar3 + 0x10f) - 0x21) {
  case 0:
    iVar3 = param_3 + 0x20;
    SETRECT(0x10a0,param_2 + 10,iVar3,param_2 + 2,param_3,&local_10);
    UNREALIZEOBJECT(0x2cf0,DAT_10f8_41de);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x2cf0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x2cf0,&local_8,unaff_SS);
    SETBRUSHORG(0x2cf0,local_6 % 8,local_8 % 8);
    FILLRECT(0x2cf0,DAT_10f8_41de,&local_10,unaff_SS);
    iVar2 = param_2 + 0x1a;
    SETRECT(0x2cf0,iVar2,iVar3,param_2 + 10,param_3,&local_10);
    piVar4 = &local_10;
    uVar7 = 1;
    uVar1 = GETSTOCKOBJECT(0x2cf0,1,piVar4);
    FILLRECT(0x2cf0,uVar1,uVar7,piVar4);
    MOVETO(0x2cf0,iVar2,param_3);
    LINETO(0x2cf0,iVar2,iVar3);
    iVar2 = param_2 + 0x1f;
    SETRECT(0x2cf0,iVar2,iVar3,param_2 + 0x1b,param_3,&local_10);
    piVar4 = &local_10;
    uVar7 = 2;
    uVar1 = GETSTOCKOBJECT(0x2cf0,2,piVar4);
    FILLRECT(0x2cf0,uVar1,uVar7,piVar4);
    uVar1 = GETSTOCKOBJECT(0x2cf0,7,param_4);
    SELECTOBJECT(0x2cf0,uVar1);
    MOVETO(0x2cf0,iVar2,param_3);
    goto LAB_10a0_2524;
  default:
    goto switchD_10a0_23d5_caseD_1;
  case 2:
    uVar1 = GETSTOCKOBJECT(0x10a0,7,param_4);
    SELECTOBJECT(0x2cf0,uVar1);
    MOVETO(0x2cf0,param_2,param_3);
    iVar3 = param_2 + 0x20;
    LINETO(0x2cf0,iVar3,param_3);
    iVar2 = param_3 + 5;
    SETRECT(0x2cf0,iVar3,iVar2,param_2,param_3 + 1,&local_10);
    piVar5 = &local_10;
    uVar7 = 2;
    uVar1 = GETSTOCKOBJECT(0x2cf0,2,piVar5);
    FILLRECT(0x2cf0,uVar1,uVar7,piVar5);
    MOVETO(0x2cf0,param_2,iVar2);
    LINETO(0x2cf0,iVar3,iVar2);
    SETRECT(0x2cf0,iVar3,param_3 + 0x16,param_2,param_3 + 6,&local_10);
    piVar5 = &local_10;
    uVar7 = 1;
    uVar1 = GETSTOCKOBJECT(0x2cf0,1,piVar5);
    FILLRECT(0x2cf0,uVar1,uVar7,piVar5);
    SETRECT(0x2cf0,iVar3,param_3 + 0x1e,param_2,param_3 + 0x16,&local_10);
    UNREALIZEOBJECT(0x2cf0,DAT_10f8_4eaa);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x2cf0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x2cf0,&local_8,unaff_SS);
    SETBRUSHORG(0x2cf0,local_6 % 8,local_8 % 8);
    unaff_SS = param_4;
    break;
  case 4:
    uVar1 = GETSTOCKOBJECT(0x10a0,7,param_4);
    SELECTOBJECT(0x2cf0,uVar1);
    MOVETO(0x2cf0,param_2,param_3);
    iVar3 = param_3 + 0x20;
    LINETO(0x2cf0,param_2,iVar3);
    iVar2 = param_2 + 5;
    SETRECT(0x2cf0,iVar2,iVar3,param_2 + 1,param_3,&local_10);
    piVar5 = &local_10;
    uVar7 = 2;
    uVar1 = GETSTOCKOBJECT(0x2cf0,2,piVar5);
    FILLRECT(0x2cf0,uVar1,uVar7,piVar5);
    MOVETO(0x2cf0,iVar2,param_3);
    LINETO(0x2cf0,iVar2,iVar3);
    SETRECT(0x2cf0,param_2 + 0x16,iVar3,param_2 + 6,param_3,&local_10);
    piVar5 = &local_10;
    uVar7 = 1;
    uVar1 = GETSTOCKOBJECT(0x2cf0,1,piVar5);
    FILLRECT(0x2cf0,uVar1,uVar7,piVar5);
    SETRECT(0x2cf0,param_2 + 0x1e,iVar3,param_2 + 0x16,param_3,&local_10);
    UNREALIZEOBJECT(0x2cf0,DAT_10f8_495c);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x2cf0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x2cf0,&local_8,unaff_SS);
    SETBRUSHORG(0x2cf0,local_6 % 8,local_8 % 8);
    unaff_SS = param_4;
    break;
  case 6:
    iVar2 = param_2 + 0x20;
    SETRECT(0x10a0,iVar2,param_3 + 10,param_2,param_3 + 2,&local_10);
    UNREALIZEOBJECT(0x2cf0,DAT_10f8_3cf8);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x2cf0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x2cf0,&local_8,unaff_SS);
    SETBRUSHORG(0x2cf0,local_6 % 8,local_8 % 8);
    FILLRECT(0x2cf0,DAT_10f8_3cf8,&local_10,unaff_SS);
    iVar3 = param_3 + 0x1a;
    SETRECT(0x2cf0,iVar2,iVar3,param_2,param_3 + 10,&local_10);
    piVar4 = &local_10;
    uVar7 = 1;
    uVar1 = GETSTOCKOBJECT(0x2cf0,1,piVar4);
    FILLRECT(0x2cf0,uVar1,uVar7,piVar4);
    MOVETO(0x2cf0,param_2,iVar3);
    LINETO(0x2cf0,iVar2,iVar3);
    iVar3 = param_3 + 0x1f;
    SETRECT(0x2cf0,iVar2,iVar3,param_2,param_3 + 0x1b,&local_10);
    piVar4 = &local_10;
    uVar7 = 2;
    uVar1 = GETSTOCKOBJECT(0x2cf0,2,piVar4);
    FILLRECT(0x2cf0,uVar1,uVar7,piVar4);
    uVar1 = GETSTOCKOBJECT(0x2cf0,7,param_4);
    SELECTOBJECT(0x2cf0,uVar1);
    MOVETO(0x2cf0,param_2,iVar3);
LAB_10a0_2524:
    iVar3 = LINETO(0x2cf0,iVar2,iVar3);
    DAT_10f8_05b4 = 1;
    return iVar3;
  case 0xf:
  case 0x13:
    SETRECT(0x10a0,param_2 + 0xc,param_3 + 0x20,param_2,param_3,&local_10);
    FILLRECT(0x2cf0,DAT_10f8_3d08,&local_10,unaff_SS);
    iVar3 = param_2 + 0x14;
    SETRECT(0x2cf0,iVar3,param_3 + 0x20,param_2 + 0xc,param_3,&local_10);
    UNREALIZEOBJECT(0x2cf0,DAT_10f8_4ea0);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x2cf0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x2cf0,&local_8,unaff_SS);
    SETBRUSHORG(0x2cf0,local_6 % 8,local_8 % 8);
    FILLRECT(0x2cf0,DAT_10f8_4ea0,&local_10,unaff_SS);
    iVar2 = param_3;
    goto LAB_10a0_2a05;
  case 0x11:
  case 0x15:
    SETRECT(0x10a0,param_2 + 0x20,param_3 + 0xc,param_2,param_3,&local_10);
    FILLRECT(0x2cf0,DAT_10f8_3d08,&local_10,unaff_SS);
    SETRECT(0x2cf0,param_2 + 0x20,param_3 + 0x14,param_2,param_3 + 0xc,&local_10);
    UNREALIZEOBJECT(0x2cf0,DAT_10f8_4ea2);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x2cf0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x2cf0,&local_8,unaff_SS);
    SETBRUSHORG(0x2cf0,local_6 % 8,local_8 % 8);
    FILLRECT(0x2cf0,DAT_10f8_4ea2,&local_10,unaff_SS);
    iVar3 = param_2;
    iVar2 = param_3 + 0x14;
LAB_10a0_2a05:
    SETRECT(0x2cf0,param_2 + 0x20,param_3 + 0x20,iVar3,iVar2,&local_10);
    piVar4 = &local_10;
    piVar6 = DAT_10f8_3d08;
  }
  iVar3 = FILLRECT(0x2cf0,piVar6,piVar4,unaff_SS);
switchD_10a0_23d5_caseD_1:
  DAT_10f8_05b4 = 1;
  return iVar3;
}


