// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:0066; signature and types are provisional.
// Calls: [FUN_1040_1faa, FUN_1050_00f0]
// Callers: [FUN_1038_24ce, FUN_1070_0a1a, FUN_1050_0162, FUN_1078_2206, FUN_1050_1538, FUN_1080_1880, FUN_1038_1da4, FUN_10b8_0000, FUN_1020_0af6, FUN_1070_038c, FUN_1040_1bac, FUN_1050_0ab2, FUN_1050_00f0, FUN_1098_1a1c, FUN_1040_18f4, FUN_1028_181c, FUN_1058_0470, FUN_1058_0a58, FUN_1040_1afe, FUN_1070_0466, FUN_1078_5262, FUN_10c8_0ed2]

void __stdcall16far FUN_1050_0066(int *param_1)

{
  int iVar1;
  
  iVar1 = *param_1;
  if ((*(byte *)(iVar1 + 9) & 0x80) == 0) {
    if (*(int *)(iVar1 + 6) != 0) {
      FUN_1040_1faa(*(undefined2 *)(iVar1 + 6));
    }
    FUN_1040_1faa(param_1);
  }
  else {
    FUN_1050_00f0(param_1);
  }
  return;
}


