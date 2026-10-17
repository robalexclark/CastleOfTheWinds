// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:04d4; signature and types are provisional.
// Calls: [FUN_1048_0298, FUN_1068_04d4]
// Callers: [FUN_1068_04d4, FUN_1068_0162]

undefined2 __stdcall16far FUN_1068_04d4(int *param_1,int *param_2)

{
  int iVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  
  if (param_1 == (int *)0x0) {
LAB_1068_0504:
    iVar1 = *param_2;
    if ((*(byte *)(iVar1 + 9) & 6) == 2) {
      FUN_1048_0298(1,0x428);
      return 1;
    }
    iVar2 = *(int *)(iVar1 + 0x24);
    for (uVar4 = iVar1 + 0x28; uVar4 < iVar2 * 5 + iVar1 + 0x28U; uVar4 = uVar4 + 5) {
      if (((*(int *)(uVar4 + 3) != 0) &&
          ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 0x80) != 0)) &&
         (iVar3 = FUN_1068_04d4(0,*(undefined2 *)(uVar4 + 3)), iVar3 != 0)) {
        return 1;
      }
    }
  }
  else {
    for (; param_1 != (int *)0x0; param_1 = (int *)*(undefined2 *)(*param_1 + 10)) {
      if ((*(byte *)(*param_1 + 9) & 6) == 2) goto LAB_1068_0504;
    }
  }
  return 0;
}


