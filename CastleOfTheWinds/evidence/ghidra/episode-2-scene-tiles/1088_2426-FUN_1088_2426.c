// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:2426; signature and types are provisional.
// Calls: [GDI::LPTODP, GDI::UNREALIZEOBJECT, GDI::MOVETO, GDI::GETSTOCKOBJECT, GDI::LINETO, GDI::SELECTOBJECT, USER::SETRECT, USER::FILLRECT, USER::CLIENTTOSCREEN, GDI::SETBRUSHORG]
// Callers: [FUN_1088_08fa]

int __stdcall16far FUN_1088_2426(byte *param_1,int param_2,int param_3,int *param_4)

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
  uStack_4 = 0x10d8;
  iVar3 = (uint)*param_1 * 4;
  piVar6 = unaff_SS;
  piVar4 = unaff_SS;
  switch(*(byte *)(iVar3 + 0xf7) - 0x21) {
  case 0:
    iVar3 = param_3 + 0x20;
    SETRECT(0x1088,param_2 + 10,iVar3,param_2 + 2,param_3,&local_10);
    UNREALIZEOBJECT(0x32f0,DAT_10d8_42e4);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x32f0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x32f0,&local_8,unaff_SS);
    SETBRUSHORG(0x32f0,local_6 % 8,local_8 % 8);
    FILLRECT(0x32f0,DAT_10d8_42e4,&local_10,unaff_SS);
    iVar2 = param_2 + 0x1a;
    SETRECT(0x32f0,iVar2,iVar3,param_2 + 10,param_3,&local_10);
    piVar4 = &local_10;
    uVar7 = 1;
    uVar1 = GETSTOCKOBJECT(0x32f0,1,piVar4);
    FILLRECT(0x32f0,uVar1,uVar7,piVar4);
    MOVETO(0x32f0,iVar2,param_3);
    LINETO(0x32f0,iVar2,iVar3);
    iVar2 = param_2 + 0x1f;
    SETRECT(0x32f0,iVar2,iVar3,param_2 + 0x1b,param_3,&local_10);
    piVar4 = &local_10;
    uVar7 = 2;
    uVar1 = GETSTOCKOBJECT(0x32f0,2,piVar4);
    FILLRECT(0x32f0,uVar1,uVar7,piVar4);
    uVar1 = GETSTOCKOBJECT(0x32f0,7,param_4);
    SELECTOBJECT(0x32f0,uVar1);
    MOVETO(0x32f0,iVar2,param_3);
    goto LAB_1088_25a4;
  default:
    goto switchD_1088_2455_caseD_1;
  case 2:
    uVar1 = GETSTOCKOBJECT(0x1088,7,param_4);
    SELECTOBJECT(0x32f0,uVar1);
    MOVETO(0x32f0,param_2,param_3);
    iVar3 = param_2 + 0x20;
    LINETO(0x32f0,iVar3,param_3);
    iVar2 = param_3 + 5;
    SETRECT(0x32f0,iVar3,iVar2,param_2,param_3 + 1,&local_10);
    piVar5 = &local_10;
    uVar7 = 2;
    uVar1 = GETSTOCKOBJECT(0x32f0,2,piVar5);
    FILLRECT(0x32f0,uVar1,uVar7,piVar5);
    MOVETO(0x32f0,param_2,iVar2);
    LINETO(0x32f0,iVar3,iVar2);
    SETRECT(0x32f0,iVar3,param_3 + 0x16,param_2,param_3 + 6,&local_10);
    piVar5 = &local_10;
    uVar7 = 1;
    uVar1 = GETSTOCKOBJECT(0x32f0,1,piVar5);
    FILLRECT(0x32f0,uVar1,uVar7,piVar5);
    SETRECT(0x32f0,iVar3,param_3 + 0x1e,param_2,param_3 + 0x16,&local_10);
    UNREALIZEOBJECT(0x32f0,DAT_10d8_4fc2);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x32f0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x32f0,&local_8,unaff_SS);
    SETBRUSHORG(0x32f0,local_6 % 8,local_8 % 8);
    unaff_SS = param_4;
    break;
  case 4:
    uVar1 = GETSTOCKOBJECT(0x1088,7,param_4);
    SELECTOBJECT(0x32f0,uVar1);
    MOVETO(0x32f0,param_2,param_3);
    iVar3 = param_3 + 0x20;
    LINETO(0x32f0,param_2,iVar3);
    iVar2 = param_2 + 5;
    SETRECT(0x32f0,iVar2,iVar3,param_2 + 1,param_3,&local_10);
    piVar5 = &local_10;
    uVar7 = 2;
    uVar1 = GETSTOCKOBJECT(0x32f0,2,piVar5);
    FILLRECT(0x32f0,uVar1,uVar7,piVar5);
    MOVETO(0x32f0,iVar2,param_3);
    LINETO(0x32f0,iVar2,iVar3);
    SETRECT(0x32f0,param_2 + 0x16,iVar3,param_2 + 6,param_3,&local_10);
    piVar5 = &local_10;
    uVar7 = 1;
    uVar1 = GETSTOCKOBJECT(0x32f0,1,piVar5);
    FILLRECT(0x32f0,uVar1,uVar7,piVar5);
    SETRECT(0x32f0,param_2 + 0x1e,iVar3,param_2 + 0x16,param_3,&local_10);
    UNREALIZEOBJECT(0x32f0,DAT_10d8_4a62);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x32f0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x32f0,&local_8,unaff_SS);
    SETBRUSHORG(0x32f0,local_6 % 8,local_8 % 8);
    unaff_SS = param_4;
    break;
  case 6:
    iVar2 = param_2 + 0x20;
    SETRECT(0x1088,iVar2,param_3 + 10,param_2,param_3 + 2,&local_10);
    UNREALIZEOBJECT(0x32f0,DAT_10d8_3d08);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x32f0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x32f0,&local_8,unaff_SS);
    SETBRUSHORG(0x32f0,local_6 % 8,local_8 % 8);
    FILLRECT(0x32f0,DAT_10d8_3d08,&local_10,unaff_SS);
    iVar3 = param_3 + 0x1a;
    SETRECT(0x32f0,iVar2,iVar3,param_2,param_3 + 10,&local_10);
    piVar4 = &local_10;
    uVar7 = 1;
    uVar1 = GETSTOCKOBJECT(0x32f0,1,piVar4);
    FILLRECT(0x32f0,uVar1,uVar7,piVar4);
    MOVETO(0x32f0,param_2,iVar3);
    LINETO(0x32f0,iVar2,iVar3);
    iVar3 = param_3 + 0x1f;
    SETRECT(0x32f0,iVar2,iVar3,param_2,param_3 + 0x1b,&local_10);
    piVar4 = &local_10;
    uVar7 = 2;
    uVar1 = GETSTOCKOBJECT(0x32f0,2,piVar4);
    FILLRECT(0x32f0,uVar1,uVar7,piVar4);
    uVar1 = GETSTOCKOBJECT(0x32f0,7,param_4);
    SELECTOBJECT(0x32f0,uVar1);
    MOVETO(0x32f0,param_2,iVar3);
LAB_1088_25a4:
    iVar3 = LINETO(0x32f0,iVar2,iVar3);
    DAT_10d8_04d8 = 1;
    return iVar3;
  case 0xf:
  case 0x13:
    SETRECT(0x1088,param_2 + 0xc,param_3 + 0x20,param_2,param_3,&local_10);
    FILLRECT(0x32f0,DAT_10d8_3d18,&local_10,unaff_SS);
    iVar3 = param_2 + 0x14;
    SETRECT(0x32f0,iVar3,param_3 + 0x20,param_2 + 0xc,param_3,&local_10);
    UNREALIZEOBJECT(0x32f0,DAT_10d8_4fb8);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x32f0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x32f0,&local_8,unaff_SS);
    SETBRUSHORG(0x32f0,local_6 % 8,local_8 % 8);
    FILLRECT(0x32f0,DAT_10d8_4fb8,&local_10,unaff_SS);
    iVar2 = param_3;
    goto LAB_1088_2a85;
  case 0x11:
  case 0x15:
    SETRECT(0x1088,param_2 + 0x20,param_3 + 0xc,param_2,param_3,&local_10);
    FILLRECT(0x32f0,DAT_10d8_3d18,&local_10,unaff_SS);
    SETRECT(0x32f0,param_2 + 0x20,param_3 + 0x14,param_2,param_3 + 0xc,&local_10);
    UNREALIZEOBJECT(0x32f0,DAT_10d8_4fba);
    local_8 = local_10;
    local_6 = local_e;
    LPTODP(0x32f0,1,&local_8,unaff_SS);
    CLIENTTOSCREEN(0x32f0,&local_8,unaff_SS);
    SETBRUSHORG(0x32f0,local_6 % 8,local_8 % 8);
    FILLRECT(0x32f0,DAT_10d8_4fba,&local_10,unaff_SS);
    iVar3 = param_2;
    iVar2 = param_3 + 0x14;
LAB_1088_2a85:
    SETRECT(0x32f0,param_2 + 0x20,param_3 + 0x20,iVar3,iVar2,&local_10);
    piVar4 = &local_10;
    piVar6 = DAT_10d8_3d18;
  }
  iVar3 = FILLRECT(0x32f0,piVar6,piVar4,unaff_SS);
switchD_1088_2455_caseD_1:
  DAT_10d8_04d8 = 1;
  return iVar3;
}


