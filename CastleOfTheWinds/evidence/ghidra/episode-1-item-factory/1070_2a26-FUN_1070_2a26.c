// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:2a26; signature and types are provisional.
// Calls: [FUN_1058_0314]
// Callers: [FUN_1070_1fda, FUN_10a8_368c, FUN_1070_0000, FUN_1070_1804, FUN_1070_1c3c, FUN_1070_02ac, FUN_1070_10e4, FUN_1050_1136, FUN_1070_068a, FUN_1070_212e, FUN_1050_1e02, FUN_1070_193e, FUN_1070_23ea, FUN_1070_1e1e, FUN_1070_0470, FUN_1070_0eda, FUN_1070_131e, FUN_1070_07ea, FUN_1070_0900, FUN_1070_0a58]

int __stdcall16far
FUN_1070_2a26(byte param_1,undefined2 param_2,int param_3,undefined2 param_4,uint param_5)

{
  int iVar1;
  int iVar2;
  
  do {
    iVar1 = FUN_1058_0314(param_2);
  } while (*(char *)(iVar1 + param_3) == '\0');
  while ((iVar2 = iVar1, iVar2 != 0 && (param_5 < *(byte *)(param_3 + iVar2)))) {
    do {
      iVar1 = FUN_1058_0314(iVar2);
    } while (*(char *)(iVar1 + param_3) == '\0');
  }
  if (((param_1 & 2) != 0) && (iVar2 == 0)) {
    iVar2 = 1;
  }
  return iVar2;
}


