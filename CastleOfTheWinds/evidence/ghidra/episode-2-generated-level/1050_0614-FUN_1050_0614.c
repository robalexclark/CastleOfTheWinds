// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:0614; signature and types are provisional.
// Calls: [FUN_1030_0298]
// Callers: [FUN_10c8_0ed2, FUN_1050_0162, FUN_10c8_0d28]

undefined2 __stdcall16far FUN_1050_0614(int param_1,int param_2,byte *param_3,int param_4)

{
  int iVar1;
  
  iVar1 = param_2 * 5 + param_4;
  if ((*DAT_10d8_4ef0 == param_4) &&
     (((((param_2 == 5 && (*param_3 == 8)) && ((int *)*(int *)(param_4 + 0x35) != (int *)0x0)) &&
       (*(char *)(*(int *)*(int *)(param_4 + 0x35) + 1) == '\x11')) ||
      (((param_2 == 2 && (*param_3 == 6)) &&
       ((param_3[1] == 0x11 && (*(int *)(param_4 + 0x44) != 0)))))))) {
    if (param_1 == 0) {
      FUN_1030_0298(1,0x2dc);
    }
  }
  else if ((*(int *)(iVar1 + 0x2b) == 0) &&
          ((((*(byte *)(iVar1 + 0x28) & 0x7f) == 0 || ((*(byte *)(iVar1 + 0x28) & 0x7f) == *param_3)
            ) && ((*(char *)(iVar1 + 0x2a) == '\0' || (*(byte *)(iVar1 + 0x2a) == param_3[1])))))) {
    return 1;
  }
  return 0;
}


