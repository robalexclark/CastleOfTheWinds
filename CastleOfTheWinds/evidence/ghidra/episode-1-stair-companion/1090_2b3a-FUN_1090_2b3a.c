// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2b3a; signature and types are provisional.
// Calls: []
// Callers: [FUN_1058_1dba]

undefined2 __stdcall16far FUN_1090_2b3a(int param_1)

{
  int *piVar1;
  int *piVar2;
  undefined2 uVar3;
  
  if ((DAT_10f8_4de0 == 0) || (DAT_10f8_4de4 != param_1)) {
    if (DAT_10f8_4154 != (int *)0x0) {
      piVar1 = (int *)*DAT_10f8_4154;
      for (piVar2 = piVar1 + 2; (piVar1 + *piVar1 * 5 + 2 != piVar2 && (piVar2[2] != param_1));
          piVar2 = piVar2 + 5) {
      }
      if (piVar1 + *piVar1 * 5 + 2 != piVar2) goto LAB_1090_2b9b;
    }
    uVar3 = 0;
  }
  else {
LAB_1090_2b9b:
    uVar3 = 1;
  }
  return uVar3;
}


