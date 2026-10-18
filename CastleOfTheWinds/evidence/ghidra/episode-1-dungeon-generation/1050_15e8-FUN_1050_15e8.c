// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:15e8; signature and types are provisional.
// Calls: [FUN_1058_0314, FUN_1050_164e]
// Callers: [FUN_1050_0a3a, FUN_1050_1f42]

undefined2 __stdcall16far FUN_1050_15e8(int param_1,int param_2,int *param_3,int *param_4)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  
  iVar4 = 0;
  do {
    iVar1 = FUN_1058_0314((DAT_10f8_0480 - param_2) + -1);
    iVar3 = iVar1 + 1;
    iVar2 = FUN_1058_0314((DAT_10f8_0482 - param_1) + -1);
    iVar3 = FUN_1050_164e(param_1,param_2,iVar2 + 1,iVar3);
    if (iVar3 != 0) {
      *param_4 = iVar1 + 1;
      *param_3 = iVar2 + 1;
      return 1;
    }
    iVar4 = iVar4 + 1;
  } while (iVar4 < 10);
  return 0;
}


