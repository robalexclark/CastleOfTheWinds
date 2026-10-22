// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:1ba0; signature and types are provisional.
// Calls: [FUN_1058_1f58, FUN_1058_1fac, FUN_1010_01fa]
// Callers: [FUN_10b0_191c, FUN_10b0_0ba6, FUN_10b0_1a82]

int * __stdcall16far FUN_10b0_1ba0(undefined2 param_1)

{
  int iVar1;
  int *piVar2;
  uint uVar3;
  uint uVar4;
  int unaff_BP;
  byte local_5 [3];
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  local_5[1] = 0xf8;
  local_5[2] = 0x10;
  iVar1 = FUN_1010_01fa(local_5,1,1,param_1);
  if (iVar1 == 1) {
    piVar2 = (int *)FUN_1058_1f58(local_5[0] + 1,0x42);
    iVar1 = *piVar2;
    uVar4 = (uint)local_5[0];
    uVar3 = FUN_1010_01fa(iVar1,1,uVar4,param_1);
    if (uVar3 == uVar4) {
      *(undefined1 *)((uint)local_5[0] + iVar1) = 0;
      return piVar2;
    }
    FUN_1058_1fac(piVar2);
  }
  return (int *)0x0;
}


