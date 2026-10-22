// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:1bbe; signature and types are provisional.
// Calls: [KERNEL::LOADRESOURCE, KERNEL::LOCKRESOURCE, USER::GETDC, USER::RELEASEDC, FUN_1070_20ea, KERNEL::GLOBALUNLOCK, USER::ENABLEWINDOW, USER::SETRECT, KERNEL::FINDRESOURCE, USER::DRAWTEXT, USER::CREATEWINDOW, KERNEL::FREERESOURCE]
// Callers: [FUN_1078_3074, FUN_1028_0000, FUN_1078_1aa0, FUN_1068_070a, FUN_1070_0c64, FUN_1078_34b2, FUN_1098_0ba6, FUN_1070_2914, REVIEWHISTORYDLGPROC, CREATECHARDLGPROC, FUN_1078_13e2]

void __stdcall16far FUN_1070_1bbe(undefined2 param_1,int param_2,undefined2 param_3)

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
  uStack_4 = 0x10d8;
  ((undefined1 *)&DAT_10d8_4e34)[param_2] = 1;
  uVar5 = DAT_10d8_3d38;
  iVar1 = FINDRESOURCE(unaff_CS,0x104,0,param_2,0);
  if ((iVar1 != 0) && (uVar7 = DAT_10d8_3d38, local_8 = LOADRESOURCE(0x32f0,iVar1), local_8 != 0)) {
    local_10 = LOCKRESOURCE(0x32f0,local_8,uVar7,uVar5);
    if (local_10 == 0) {
      FREERESOURCE(0x32f0,local_8);
    }
    else {
      uVar5 = 0x1c28;
      FUN_1070_20ea(local_10);
      iVar1 = DAT_10d8_4238 * 0x50;
      iVar6 = 0x1c39;
      iVar2 = GETDC(0x32f0,0);
      if (iVar2 == 0) {
        iVar2 = DAT_10d8_423a * 0x19;
      }
      else {
        SETRECT(0x32f0,0,iVar1,0,0,local_18);
        iVar6 = iVar2;
        DRAWTEXT(0x32f0,0xc10,local_18,unaff_SS,0xffff,local_10);
        local_6 = local_12;
        uVar5 = 0;
        RELEASEDC(0x32f0,iVar2);
        iVar2 = local_6;
      }
      uVar4 = iVar1 + DAT_10d8_4238 * 2;
      iVar3 = (uVar4 - DAT_10d8_422a & -(uint)(uVar4 < DAT_10d8_422a)) + DAT_10d8_422a;
      uVar4 = iVar2 + DAT_10d8_423a * 5;
      iVar2 = (uVar4 - DAT_10d8_422c & -(uint)(uVar4 < DAT_10d8_422c)) + DAT_10d8_422c;
      iVar1 = local_8;
      GLOBALUNLOCK(0x32f0,local_8,uVar5,iVar6);
      iVar1 = CREATEWINDOW(0x32f0,param_2,param_1,DAT_10d8_3d38,0,param_3,iVar2,iVar3,
                           -(iVar2 - DAT_10d8_422c) >> 1,-(iVar3 - DAT_10d8_422a) >> 1,0,0x9240,0,0,
                           0x112,0x10d8,iVar1);
      if (iVar1 != 0) {
        ENABLEWINDOW(0x32f0,0);
      }
    }
  }
  return;
}


