// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:1aee; signature and types are provisional.
// Calls: [KERNEL::FINDRESOURCE, KERNEL::LOADRESOURCE, KERNEL::LOCKRESOURCE, USER::CREATEWINDOW, USER::RELEASEDC, KERNEL::GLOBALUNLOCK, FUN_1088_203c, USER::GETDC, USER::SETRECT, KERNEL::FREERESOURCE, USER::ENABLEWINDOW, USER::DRAWTEXT]
// Callers: [FUN_1090_0b14, FUN_1050_0714, FUN_10a8_3266, FUN_1080_070a, FUN_10a8_2ffe, REVIEWHISTORYDLGPROC, FUN_1090_0cd6, FUN_1088_0b70, FUN_1028_0298]

void __stdcall16far FUN_1088_1aee(undefined2 param_1,int param_2,undefined2 param_3)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int unaff_BP;
  uint uVar4;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined2 uVar5;
  int iVar6;
  undefined2 uVar7;
  undefined1 local_18 [6];
  int local_12;
  long local_10;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  ((undefined1 *)&DAT_10f8_4d2e)[param_2] = 1;
  uVar5 = DAT_10f8_3d28;
  iVar1 = FINDRESOURCE(unaff_CS,0x104,0,param_2,0);
  if ((iVar1 != 0) && (uVar7 = DAT_10f8_3d28, local_8 = LOADRESOURCE(0x2cf0,iVar1), local_8 != 0)) {
    local_10 = LOCKRESOURCE(0x2cf0,local_8,uVar7,uVar5);
    if (local_10 == 0) {
      FREERESOURCE(0x2cf0,local_8);
    }
    else {
      uVar5 = 7000;
      FUN_1088_203c(local_10);
      iVar1 = DAT_10f8_4132 * 0x50;
      iVar6 = 0x1b69;
      iVar2 = GETDC(0x2cf0,0);
      if (iVar2 == 0) {
        iVar2 = DAT_10f8_4134 * 0x19;
      }
      else {
        SETRECT(0x2cf0,0,iVar1,0,0,local_18);
        iVar6 = iVar2;
        DRAWTEXT(0x2cf0,0xc10,local_18,unaff_SS,0xffff,local_10);
        local_6 = local_12;
        uVar5 = 0;
        RELEASEDC(0x2cf0,iVar2);
        iVar2 = local_6;
      }
      uVar4 = iVar1 + DAT_10f8_4132 * 2;
      iVar3 = (uVar4 - DAT_10f8_4124 & -(uint)(uVar4 < DAT_10f8_4124)) + DAT_10f8_4124;
      uVar4 = iVar2 + DAT_10f8_4134 * 5;
      iVar2 = (uVar4 - DAT_10f8_4126 & -(uint)(uVar4 < DAT_10f8_4126)) + DAT_10f8_4126;
      iVar1 = local_8;
      GLOBALUNLOCK(0x2cf0,local_8,uVar5,iVar6);
      iVar1 = CREATEWINDOW(0x2cf0,param_2,param_1,DAT_10f8_3d28,0,param_3,iVar2,iVar3,
                           -(iVar2 - DAT_10f8_4126) >> 1,-(iVar3 - DAT_10f8_4124) >> 1,0,0x9240,0,0,
                           0x112,0x10f8,iVar1);
      if (iVar1 != 0) {
        ENABLEWINDOW(0x2cf0,0);
      }
    }
  }
  return;
}


