// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:0614; signature and types are provisional.
// Calls: [FUN_1048_0298]
// Callers: [FUN_1020_0ed0, FUN_1068_0162, FUN_1020_0d26]

undefined2 __stdcall16far FUN_1068_0614(int param_1,int param_2,byte *param_3,int param_4)

{
  int iVar1;
  
  iVar1 = param_2 * 5 + param_4;
  if ((*DAT_10f8_4dea == param_4) &&
     (((((param_2 == 5 && (*param_3 == 8)) && ((int *)*(int *)(param_4 + 0x35) != (int *)0x0)) &&
       (*(char *)(*(int *)*(int *)(param_4 + 0x35) + 1) == '\x11')) ||
      (((param_2 == 2 && (*param_3 == 6)) &&
       ((param_3[1] == 0x11 && (*(int *)(param_4 + 0x44) != 0)))))))) {
    if (param_1 == 0) {
      FUN_1048_0298(1,0x2dc);
    }
  }
  else if ((*(int *)(iVar1 + 0x2b) == 0) &&
          ((((*(byte *)(iVar1 + 0x28) & 0x7f) == 0 || (*param_3 == (*(byte *)(iVar1 + 0x28) & 0x7f))
            ) && ((*(char *)(iVar1 + 0x2a) == '\0' || (*(byte *)(iVar1 + 0x2a) == param_3[1])))))) {
    return 1;
  }
  return 0;
}


