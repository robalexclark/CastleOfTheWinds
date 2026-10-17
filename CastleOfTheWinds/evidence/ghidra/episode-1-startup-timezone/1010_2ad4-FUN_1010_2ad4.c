// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:2ad4; signature and types are provisional.
// Calls: [FUN_1010_2c1a, FUN_1010_2bfe]
// Callers: [FUN_1010_27b6]

int __cdecl16far FUN_1010_2ad4(int param_1)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  int *piVar4;
  
  piVar4 = DAT_10f8_08d8;
  if ((DAT_10f8_08d8 != (int *)0x0) && (param_1 != 0)) {
    uVar1 = FUN_1010_2bfe(param_1);
    for (; *piVar4 != 0; piVar4 = piVar4 + 1) {
      uVar2 = FUN_1010_2bfe(*piVar4);
      if (((uVar1 < uVar2) && (*(char *)(*piVar4 + uVar1) == '=')) &&
         (iVar3 = FUN_1010_2c1a(*piVar4,param_1,uVar1), iVar3 == 0)) {
        return *piVar4 + uVar1 + 1;
      }
    }
  }
  return 0;
}


