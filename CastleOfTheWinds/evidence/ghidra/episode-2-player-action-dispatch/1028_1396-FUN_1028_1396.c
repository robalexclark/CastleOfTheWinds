// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:1396; signature and types are provisional.
// Calls: [FUN_1078_5188, FUN_1040_031a, FUN_1078_5112]
// Callers: [FUN_1028_127e]

bool __stdcall16far FUN_1028_1396(int param_1)

{
  int iVar1;
  undefined2 *puVar2;
  int iVar3;
  
  iVar3 = 0;
  if (DAT_10d8_4e2c != 0) {
    puVar2 = (undefined2 *)&DAT_10d8_4e76;
    do {
      iVar1 = FUN_1078_5112(*puVar2,param_1);
      if (iVar1 != 0) {
        iVar3 = iVar3 + (uint)*(byte *)(puVar2 + 1);
      }
      puVar2 = puVar2 + 3;
    } while (puVar2 < (undefined2 *)&DAT_10d8_4e8e);
  }
  iVar1 = FUN_1078_5188(param_1);
  iVar3 = (((DAT_10d8_4e0a - iVar1) + 9) * 5 - (int)*(char *)(param_1 + 0x1a)) + DAT_10d8_4e16 +
          iVar3 + (1 - DAT_10d8_4d66) * DAT_10d8_00a6;
  if (iVar3 < 1) {
    iVar3 = 1;
  }
  iVar1 = FUN_1040_031a(100);
  return iVar1 < iVar3;
}


