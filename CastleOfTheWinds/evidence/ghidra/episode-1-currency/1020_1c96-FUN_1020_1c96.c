// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:1c96; signature and types are provisional.
// Calls: [USER::INVALIDATERECT]
// Callers: [FUN_1058_176a, FUN_1058_18f6]

void __cdecl16far FUN_1020_1c96(void)

{
  int iVar1;
  undefined2 *puVar2;
  undefined2 unaff_CS;
  
  puVar2 = (undefined2 *)&DAT_10f8_4b60;
  if ((*(int *)(*DAT_10f8_4dea + 0x71) != 0) && (iVar1 = 0, 0 < DAT_10f8_4cbc)) {
    do {
      if (*(int *)((int)puVar2 + 0xf) == *(int *)(*DAT_10f8_4dea + 0x71)) {
        INVALIDATERECT(unaff_CS,0,0,0,*puVar2);
        return;
      }
      puVar2 = (undefined2 *)((int)puVar2 + 0x11);
      iVar1 = iVar1 + 1;
    } while (iVar1 < DAT_10f8_4cbc);
  }
  return;
}


