// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:1372; signature and types are provisional.
// Calls: [FUN_1090_2cbe, FUN_1058_0314, FUN_1090_2c48]
// Callers: [FUN_1040_125a]

bool __stdcall16far FUN_1040_1372(int param_1)

{
  int iVar1;
  undefined2 *puVar2;
  int iVar3;
  
  iVar3 = 0;
  if (DAT_10f8_4d26 != 0) {
    puVar2 = (undefined2 *)&DAT_10f8_4d70;
    do {
      iVar1 = FUN_1090_2c48(*puVar2,param_1);
      if (iVar1 != 0) {
        iVar3 = iVar3 + (uint)*(byte *)(puVar2 + 1);
      }
      puVar2 = puVar2 + 3;
    } while (puVar2 < (undefined2 *)&DAT_10f8_4d88);
  }
  iVar1 = FUN_1090_2cbe(param_1);
  iVar3 = (((DAT_10f8_4d04 - iVar1) + 9) * 5 - (int)*(char *)(param_1 + 0x1a)) + iVar3 +
          DAT_10f8_4d10 + (1 - DAT_10f8_4c60) * DAT_10f8_00a6;
  if (iVar3 < 1) {
    iVar3 = 1;
  }
  iVar1 = FUN_1058_0314(100);
  return iVar1 < iVar3;
}


