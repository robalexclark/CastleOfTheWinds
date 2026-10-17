// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:1afa; signature and types are provisional.
// Calls: [FUN_1068_0000, FUN_1070_20d8, FUN_1068_07c2, FUN_1068_00f0]
// Callers: [FUN_1090_1140, FUN_1008_3168]

int * __cdecl16far FUN_1068_1afa(void)

{
  int *piVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  
  piVar1 = (int *)FUN_1068_07c2(2,0xd,0x10,0);
  if (piVar1 == (int *)0x0) {
LAB_1068_1b23:
    piVar1 = (int *)0x0;
  }
  else {
    iVar4 = 0;
    iVar3 = 0;
    do {
      iVar2 = FUN_1068_0000(1);
      if (iVar2 == 0) {
        FUN_1068_00f0(piVar1);
        goto LAB_1068_1b23;
      }
      FUN_1070_20d8(0,0,iVar3 + 1,iVar2);
      *(int *)(*piVar1 + iVar4 + 0x2b) = iVar2;
      iVar3 = iVar3 + 1;
      iVar4 = iVar4 + 5;
    } while (iVar4 < 0x14);
  }
  return piVar1;
}


