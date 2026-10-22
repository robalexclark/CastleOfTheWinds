// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:17da; signature and types are provisional.
// Calls: [FUN_10b0_184a, FUN_1010_02ea]
// Callers: [FUN_10b0_1724]

undefined2 __stdcall16far FUN_10b0_17da(undefined2 param_1,int *param_2)

{
  int iVar1;
  undefined2 uVar2;
  int iVar3;
  int iVar4;
  
  iVar4 = 0x16;
  iVar3 = *param_2;
  if (1 < (*(byte *)(iVar3 + 10) & 0xf)) {
    iVar4 = (*(uint *)(iVar3 + 10) & 0xf) * 10 + 0xc;
  }
  iVar1 = FUN_1010_02ea(iVar3,1,iVar4,param_1);
  if (iVar1 == iVar4) {
    if (*(int *)(iVar3 + 6) != 0) {
      iVar3 = FUN_10b0_184a(param_1,*(undefined2 *)(iVar3 + 6));
      if (iVar3 == 0) goto LAB_10b0_1822;
    }
    uVar2 = 1;
  }
  else {
LAB_10b0_1822:
    uVar2 = 0;
  }
  return uVar2;
}


