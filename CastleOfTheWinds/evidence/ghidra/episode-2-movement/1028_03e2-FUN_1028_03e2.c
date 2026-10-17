// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:03e2; signature and types are provisional.
// Calls: [FUN_1088_2290]
// Callers: [FUN_1028_0000]

undefined2 __stdcall16far FUN_1028_03e2(char *param_1)

{
  char cVar1;
  int iVar2;
  
  cVar1 = *param_1;
  if (((((cVar1 == '\"') || (cVar1 == '=')) && ((param_1[1] & 0x10U) != 0)) ||
      (iVar2 = FUN_1088_2290(cVar1), iVar2 == 0)) &&
     (((param_1[2] == '\0' ||
       (*(int *)(*(int *)((undefined2 *)&DAT_10d8_4a66)[(byte)param_1[2]] + 2) == 0)) &&
      (((param_1[1] & 0x20U) != 0 ||
       ((*(byte *)(((uint)DAT_10d8_4e22 * 0x40 + (uint)DAT_10d8_4e23) * 3 + 0xcf3) & 0x20) == 0)))))
     ) {
    return 0;
  }
  return 1;
}


