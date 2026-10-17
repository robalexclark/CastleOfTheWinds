// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1700; signature and types are provisional.
// Calls: [FUN_1010_0b0a]
// Callers: [FUN_1088_0534, FUN_1068_1d74, FUN_1058_16b6]

long __stdcall16far FUN_1058_1700(int *param_1)

{
  long lVar1;
  int iVar2;
  undefined2 *puVar3;
  long lVar4;
  int local_6;
  
  lVar1 = 0;
  iVar2 = 1;
  if (param_1 == (int *)0x0) {
    lVar1 = 0;
  }
  else {
    local_6 = 4;
    puVar3 = (undefined2 *)(*param_1 + 0x2b);
    do {
      lVar4 = FUN_1010_0b0a(*(undefined2 *)(*(int *)*puVar3 + 0x12),
                            *(undefined2 *)(*(int *)*puVar3 + 0x14),iVar2,0);
      lVar1 = lVar4 + lVar1;
      iVar2 = iVar2 * 10;
      local_6 = local_6 + -1;
      puVar3 = (undefined2 *)((int)puVar3 + 5);
    } while (local_6 != 0);
  }
  return lVar1;
}


