// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:1724; signature and types are provisional.
// Calls: [FUN_10b0_184a, FUN_10b0_17da, FUN_10b0_1724, FUN_1010_02ea]
// Callers: [FUN_10b0_1724, FUN_10b0_24c2, FUN_10b0_01fe]

undefined2 __stdcall16far FUN_10b0_1724(undefined2 param_1,int *param_2)

{
  int iVar1;
  int *piVar2;
  undefined2 uVar3;
  int iVar4;
  int iVar5;
  uint uVar6;
  
  iVar5 = 0x2d;
  iVar1 = *param_2;
  if (1 < *(uint *)(iVar1 + 0x24)) {
    iVar5 = (*(int *)(iVar1 + 0x24) + 8) * 5;
  }
  iVar5 = FUN_1010_02ea(iVar1,iVar5,1,param_1);
  if ((iVar5 == 1) &&
     ((*(int *)(iVar1 + 6) == 0 ||
      (iVar5 = FUN_10b0_184a(param_1,*(undefined2 *)(iVar1 + 6)), iVar5 != 0)))) {
    iVar5 = *(int *)(iVar1 + 0x24);
    for (uVar6 = iVar1 + 0x28; uVar6 < iVar5 * 5 + iVar1 + 0x28U; uVar6 = uVar6 + 5) {
      piVar2 = (int *)*(int *)(uVar6 + 3);
      if (piVar2 != (int *)0x0) {
        if ((*(byte *)(*piVar2 + 9) & 0x80) == 0) {
          iVar4 = FUN_10b0_17da(param_1,piVar2);
        }
        else {
          iVar4 = FUN_10b0_1724(param_1,piVar2);
        }
        if (iVar4 == 0) goto LAB_10b0_1763;
      }
    }
    uVar3 = 1;
  }
  else {
LAB_10b0_1763:
    uVar3 = 0;
  }
  return uVar3;
}


