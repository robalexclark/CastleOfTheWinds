// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:1a74; signature and types are provisional.
// Calls: [FUN_1010_0bb8, FUN_1010_0b0a]
// Callers: [FUN_1020_0ed0, FUN_1028_0f00]

void __stdcall16far FUN_1088_1a74(undefined2 param_1,undefined2 param_2)

{
  int iVar1;
  int iVar2;
  undefined4 uVar3;
  long lVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  undefined2 uVar9;
  
  uVar9 = 0;
  uVar8 = 100;
  iVar2 = (DAT_10f8_4c60 + -1) * DAT_10f8_00aa + 100;
  uVar7 = 0;
  uVar6 = 0;
  uVar5 = 100;
  iVar1 = *(int *)(DAT_10f8_05ae * 0xe + 0x528);
  uVar3 = FUN_1010_0b0a(iVar1,iVar1 >> 0xf,param_1,param_2);
  lVar4 = FUN_1010_0bb8(uVar3,uVar5,uVar6);
  uVar3 = FUN_1010_0b0a(lVar4 + CONCAT22(param_2,param_1),iVar2,uVar7);
  FUN_1010_0bb8(uVar3,uVar8,uVar9);
  return;
}


