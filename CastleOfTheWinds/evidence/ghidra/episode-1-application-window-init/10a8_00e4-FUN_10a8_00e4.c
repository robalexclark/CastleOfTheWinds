// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:00e4; signature and types are provisional.
// Calls: [FUN_1048_057e, FUN_10a8_01e0, FUN_1058_10b8, FUN_1080_070a, FUN_1058_1d72, FUN_1058_0314, FUN_1058_0bb0, FUN_1048_0298]
// Callers: [FUN_1038_04a4, WNDPROC]

void __stdcall16far FUN_10a8_00e4(int param_1)

{
  int iVar1;
  int iVar2;
  int iVar3;
  undefined2 uVar4;
  
  iVar3 = *(int *)(param_1 * 0xc + 0x640);
  iVar1 = (int)*(char *)(param_1 * 0xc + 0x63e);
  if ((iVar1 <= DAT_10f8_4d00) || (iVar2 = FUN_1058_1d72(4,0x3f4,0x3f5,DAT_10f8_4eae), iVar2 != 7))
  {
    DAT_10f8_4d00 = DAT_10f8_4d00 - iVar1;
    if ((DAT_10f8_4d00 < 0) && (iVar1 = FUN_1058_0314(100), iVar1 < DAT_10f8_4d00 * -0x14)) {
      uVar4 = 6;
      iVar1 = FUN_1058_0314(6);
      FUN_1080_070a(0,1,4,0,iVar1 + 5,uVar4);
    }
    FUN_1048_057e(1);
    if (100 < iVar3) {
      uVar4 = FUN_1058_10b8(iVar3,iVar3 >> 0xf);
      iVar3 = FUN_1058_0bb0(1,uVar4);
      if (iVar3 == 0) {
        FUN_1048_0298(1,0x27f);
        return;
      }
      iVar3 = 0;
    }
    iVar1 = FUN_10a8_01e0(1,param_1);
    if ((iVar1 == 0) && (iVar3 != 0)) {
      uVar4 = FUN_1058_10b8(iVar3,iVar3 >> 0xf);
      FUN_1058_0bb0(0,uVar4);
    }
    else if (iVar1 != 0) {
      DAT_10f8_032e = iVar3;
    }
  }
  return;
}


