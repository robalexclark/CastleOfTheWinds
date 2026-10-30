// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:17fc; signature and types are provisional.
// Calls: [FUN_1040_031a, FUN_1038_1862]
// Callers: [FUN_1038_21c4, FUN_1038_0c6c]

undefined2 __stdcall16far FUN_1038_17fc(int param_1,int param_2,int *param_3,int *param_4)

{
  int iVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  
  iVar4 = 0;
  do {
    iVar1 = FUN_1040_031a((DAT_10d8_0388 - param_2) + -1);
    iVar3 = iVar1 + 1;
    iVar2 = FUN_1040_031a((DAT_10d8_038a - param_1) + -1);
    iVar3 = FUN_1038_1862(param_1,param_2,iVar2 + 1,iVar3);
    if (iVar3 != 0) {
      *param_4 = iVar1 + 1;
      *param_3 = iVar2 + 1;
      return 1;
    }
    iVar4 = iVar4 + 1;
  } while (iVar4 < 10);
  return 0;
}


