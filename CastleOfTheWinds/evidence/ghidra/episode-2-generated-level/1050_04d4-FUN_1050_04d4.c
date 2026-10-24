// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:04d4; signature and types are provisional.
// Calls: [FUN_1030_0298, FUN_1050_04d4]
// Callers: [FUN_1050_0162, FUN_1050_04d4]

undefined2 __stdcall16far FUN_1050_04d4(int *param_1,int *param_2)

{
  int iVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  
  if (param_1 == (int *)0x0) {
LAB_1050_0504:
    iVar1 = *param_2;
    if ((*(byte *)(iVar1 + 9) & 6) == 2) {
      FUN_1030_0298(1,0x428);
      return 1;
    }
    iVar2 = *(int *)(iVar1 + 0x24);
    for (uVar4 = iVar1 + 0x28; uVar4 < iVar2 * 5 + iVar1 + 0x28U; uVar4 = uVar4 + 5) {
      if (((*(int *)(uVar4 + 3) != 0) &&
          ((*(byte *)(*(int *)*(undefined2 *)(uVar4 + 3) + 9) & 0x80) != 0)) &&
         (iVar3 = FUN_1050_04d4(0,*(undefined2 *)(uVar4 + 3)), iVar3 != 0)) {
        return 1;
      }
    }
  }
  else {
    for (; param_1 != (int *)0x0; param_1 = (int *)*(undefined2 *)(*param_1 + 10)) {
      if ((*(byte *)(*param_1 + 9) & 6) == 2) goto LAB_1050_0504;
    }
  }
  return 0;
}


