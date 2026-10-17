// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:2190; signature and types are provisional.
// Calls: [FUN_10b0_2286, FUN_10b0_2d60, FUN_10b0_2190]
// Callers: [FUN_10b0_1c8e, FUN_10b0_2190]

undefined4 __stdcall16far FUN_10b0_2190(undefined2 param_1,undefined2 param_2,int *param_3)

{
  uint uVar1;
  int iVar2;
  int *piVar3;
  int iVar4;
  int iVar5;
  int iVar6;
  undefined4 uVar7;
  
  iVar5 = 0x2d;
  iVar2 = *param_3;
  if (1 < *(uint *)(iVar2 + 0x24)) {
    iVar5 = (*(int *)(iVar2 + 0x24) + 8) * 5;
  }
  uVar7 = FUN_10b0_2d60(iVar5,iVar2,0x10f8,param_1,param_2);
  if (*(int *)(iVar2 + 6) != 0) {
    uVar7 = FUN_10b0_2286(uVar7,*(undefined2 *)(iVar2 + 6));
  }
  iVar5 = *(int *)(iVar2 + 0x24);
  for (uVar1 = iVar2 + 0x28; uVar1 < iVar5 * 5 + iVar2 + 0x28U; uVar1 = uVar1 + 5) {
    piVar3 = (int *)*(int *)(uVar1 + 3);
    if (piVar3 != (int *)0x0) {
      iVar4 = *piVar3;
      if ((*(byte *)(iVar4 + 9) & 0x80) == 0) {
        iVar6 = 0x16;
        if (1 < (*(byte *)(iVar4 + 10) & 0xf)) {
          iVar6 = (*(byte *)(iVar4 + 10) & 0xf) * 10 + 0xc;
        }
        uVar7 = FUN_10b0_2d60(iVar6,iVar4,0x10f8,uVar7);
        if (*(int *)(iVar4 + 6) != 0) {
          uVar7 = FUN_10b0_2286(uVar7,*(int *)(iVar4 + 6));
        }
      }
      else {
        uVar7 = FUN_10b0_2190(uVar7,piVar3);
      }
    }
  }
  return uVar7;
}


