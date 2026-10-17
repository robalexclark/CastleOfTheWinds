// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:03c2; signature and types are provisional.
// Calls: [FUN_10a0_2210]
// Callers: [FUN_1040_0000]

undefined2 __stdcall16far FUN_1040_03c2(char *param_1)

{
  char cVar1;
  int iVar2;
  
  cVar1 = *param_1;
  if (((((cVar1 == '\"') || (cVar1 == '=')) && ((param_1[1] & 0x10U) != 0)) ||
      (iVar2 = FUN_10a0_2210(cVar1), iVar2 == 0)) &&
     (((param_1[2] == '\0' ||
       (*(int *)(*(int *)((undefined2 *)&DAT_10f8_4960)[(byte)param_1[2]] + 2) == 0)) &&
      (((param_1[1] & 0x20U) != 0 ||
       ((*(byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce3) & 0x20) == 0)))))
     ) {
    return 0;
  }
  return 1;
}


