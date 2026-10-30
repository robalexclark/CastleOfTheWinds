// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:00e4; signature and types are provisional.
// Calls: [FUN_1040_0bb6, FUN_1030_0546, FUN_1040_031a, FUN_1040_1d70, FUN_1040_10b6, FUN_1030_0298, FUN_1068_070a, FUN_1090_01e0]
// Callers: [FUN_1020_04a4, WNDPROC]

void __stdcall16far FUN_1090_00e4(int param_1)

{
  int iVar1;
  int iVar2;
  int iVar3;
  undefined2 uVar4;
  
  iVar3 = *(int *)(param_1 * 0xc + 0x55e);
  iVar1 = (int)*(char *)(param_1 * 0xc + 0x55c);
  if ((iVar1 <= DAT_10d8_4e06) || (iVar2 = FUN_1040_1d70(4,0x3f4,0x3f5,DAT_10d8_4fc6), iVar2 != 7))
  {
    DAT_10d8_4e06 = DAT_10d8_4e06 - iVar1;
    if ((DAT_10d8_4e06 < 0) && (iVar1 = FUN_1040_031a(100), iVar1 < DAT_10d8_4e06 * -0x14)) {
      uVar4 = 6;
      iVar1 = FUN_1040_031a(6);
      FUN_1068_070a(0,1,4,0,iVar1 + 5,uVar4);
    }
    FUN_1030_0546(1);
    if (100 < iVar3) {
      uVar4 = FUN_1040_10b6(iVar3,iVar3 >> 0xf);
      iVar3 = FUN_1040_0bb6(1,uVar4);
      if (iVar3 == 0) {
        FUN_1030_0298(1,0x27f);
        return;
      }
      iVar3 = 0;
    }
    iVar1 = FUN_1090_01e0(1,param_1);
    if ((iVar1 == 0) && (iVar3 != 0)) {
      uVar4 = FUN_1040_10b6(iVar3,iVar3 >> 0xf);
      FUN_1040_0bb6(0,uVar4);
    }
    else if (iVar1 != 0) {
      DAT_10d8_023c = iVar3;
    }
  }
  return;
}


