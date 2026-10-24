// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:29f8; signature and types are provisional.
// Calls: [FUN_1040_031a]
// Callers: [FUN_1058_0470, FUN_1058_1352, FUN_1058_07ea, FUN_1058_2100, FUN_1058_23bc, FUN_1038_1350, FUN_1038_1f24, FUN_1090_364a, FUN_1058_0000, FUN_1058_0eda, FUN_1058_02ac, FUN_1058_1fac, FUN_1058_1df0, FUN_1058_0a58, FUN_1058_1972, FUN_1058_068a, FUN_1058_10e4, FUN_1058_0900, FUN_1058_1c70, FUN_1058_1838]

int __stdcall16far
FUN_1058_29f8(byte param_1,undefined2 param_2,int param_3,undefined2 param_4,uint param_5)

{
  int iVar1;
  int iVar2;
  
  do {
    iVar1 = FUN_1040_031a(param_2);
  } while (*(char *)(iVar1 + param_3) == '\0');
  while ((iVar2 = iVar1, iVar2 != 0 && (param_5 < *(byte *)(param_3 + iVar2)))) {
    do {
      iVar1 = FUN_1040_031a(iVar2);
    } while (*(char *)(iVar1 + param_3) == '\0');
  }
  if (((param_1 & 2) != 0) && (iVar2 == 0)) {
    iVar2 = 1;
  }
  return iVar2;
}


