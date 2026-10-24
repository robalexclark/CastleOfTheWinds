// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:07d4; signature and types are provisional.
// Calls: [FUN_1038_0a22, FUN_1028_07a4, USER::SETSCROLLRANGE, FUN_1038_09a4, FUN_1098_2876, FUN_1080_1c88, FUN_1088_135c, FUN_1030_0546, FUN_1098_1d8e, FUN_1038_1d08, FUN_1098_25c2, FUN_1088_21aa, KERNEL::GLOBALFREE, FUN_1088_2172, FUN_1038_1d36, FUN_1038_09d0, KERNEL::LOCALUNLOCK, FUN_1098_1ffc, KERNEL::LOCALLOCK, FUN_1078_3abe, FUN_1098_2e28, FUN_1040_04fa]
// Callers: [FUN_1038_0bf6, CREATECHARDLGPROC, FUN_1068_070a, FUN_1098_0ba6, FUN_1070_0c64]

void __stdcall16far FUN_1038_07d4(int param_1,int param_2,int param_3)

{
  int iVar1;
  uint extraout_DX;
  uint uVar2;
  uint uVar3;
  int unaff_BP;
  undefined2 uVar4;
  undefined2 uVar5;
  int local_e;
  uint local_c;
  uint local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (DAT_10d8_4fce == '\x01') {
    FUN_1038_09a4();
    if (DAT_10d8_4d74 == 0) {
      iVar1 = FUN_1098_1d8e();
      if (iVar1 == 0) goto LAB_1038_07fe;
    }
    else {
LAB_1038_07fe:
      FUN_1098_25c2();
    }
    FUN_1038_1d36();
    FUN_1038_1d08();
    FUN_1088_2172();
  }
  DAT_10d8_0096 = param_3;
  FUN_1088_21aa();
  DAT_10d8_0388 = (uint)*(byte *)(param_3 * 0x24 + 0x3da0);
  DAT_10d8_038a = (uint)*(byte *)(param_3 * 0x24 + 0x3da1);
  uVar5 = DAT_10d8_4fc6;
  SETSCROLLRANGE(0x1088,0,DAT_10d8_0388 - DAT_10d8_4e6e,0,1);
  uVar4 = DAT_10d8_4fc6;
  SETSCROLLRANGE(0x32f0,0,DAT_10d8_038a - DAT_10d8_4a64,0,0);
  uVar2 = extraout_DX;
  if (DAT_10d8_038e == 0) {
LAB_1038_08ca:
    local_8 = FUN_1098_1ffc(uVar4,uVar5);
    uVar3 = uVar2 | local_8;
    local_6 = uVar2;
    if (uVar3 != 0) goto LAB_1038_08f0;
    local_8 = FUN_1098_2876();
    local_6 = uVar3;
    if (uVar3 != 0 || local_8 != 0) goto LAB_1038_08f0;
  }
  else {
    uVar2 = (uint)((ulong)((long)DAT_10d8_0096 * 0x24) >> 0x10);
    local_e = (int)((long)DAT_10d8_0096 * 0x24);
    if (*(int *)(local_e + 0x3d96) != 2) goto LAB_1038_08ca;
    DAT_10d8_038e = 0;
    if (*(int *)((int)(undefined2 *)&DAT_10d8_3d9c + local_e) != 0) {
      GLOBALFREE(0x32f0,*(undefined2 *)((int)(undefined2 *)&DAT_10d8_3d9c + local_e));
      local_e = DAT_10d8_0096 * 0x24;
      ((undefined2 *)&DAT_10d8_3d9c)[DAT_10d8_0096 * 0x12] = 0;
    }
    if (*(int *)((int)(undefined2 *)&DAT_10d8_3d9e + local_e) != 0) {
      FUN_1098_2e28(*(undefined2 *)((int)(undefined2 *)&DAT_10d8_3d9e + local_e));
      ((undefined2 *)&DAT_10d8_3d9e)[DAT_10d8_0096 * 0x12] = 0;
    }
  }
  FUN_1038_09d0(DAT_10d8_0096);
LAB_1038_08f0:
  if (param_2 == -1) {
    FUN_1040_04fa(1,&local_c,&local_a);
  }
  else {
    iVar1 = (DAT_10d8_0096 * 9 + param_2) * 4;
    local_a = (uint)*(byte *)(iVar1 + 0x3da2);
    local_c = (uint)*(byte *)(iVar1 + 0x3da3);
  }
  FUN_1028_07a4(local_c,local_a);
  FUN_1038_0a22(local_8,local_6,DAT_10d8_0096);
  if (param_1 != 0) {
    iVar1 = LOCALLOCK(0x1028,param_1);
    *(undefined1 *)(iVar1 + 0x16) = 0xff;
    FUN_1078_3abe(local_c,local_a,iVar1);
    *(byte *)(iVar1 + 0xb) = *(byte *)(iVar1 + 0xb) | 4;
    LOCALUNLOCK(0x1078,param_1);
    FUN_1080_1c88(param_1);
    FUN_1088_135c(1,local_c,local_a);
  }
  FUN_1030_0546(4);
  return;
}


