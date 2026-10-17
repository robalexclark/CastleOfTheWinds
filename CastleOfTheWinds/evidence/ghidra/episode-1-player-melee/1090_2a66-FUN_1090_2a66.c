// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2a66; signature and types are provisional.
// Calls: [FUN_1058_1fac, FUN_1010_0932, FUN_1080_01a4]
// Callers: [FUN_10a8_3266, FUN_1040_15e4]

void __stdcall16far FUN_1090_2a66(int param_1)

{
  int *piVar1;
  int unaff_BP;
  int *piVar2;
  int *piVar3;
  undefined1 local_8 [2];
  int *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (DAT_10f8_4154 != (undefined2 *)0x0) {
    local_6 = (int *)*DAT_10f8_4154;
    piVar2 = local_6 + 2;
    piVar3 = local_6 + *local_6 * 5 + 2;
    while( true ) {
      do {
        for (; (piVar3 != piVar2 && (piVar2[2] != param_1)); piVar2 = piVar2 + 5) {
        }
        if (piVar3 == piVar2) goto LAB_1090_2b09;
      } while (piVar2[1] == 0x90);
      piVar1 = local_6;
      *piVar1 = *piVar1 + -1;
      if (*piVar1 == 0) break;
      if ((int)piVar2 - (int)piVar3 != -10) {
        piVar2[5] = piVar2[5] + *piVar2;
        FUN_1010_0932(piVar2,piVar2 + 5,(((int)piVar3 - (int)piVar2) / 10) * 10 + -10);
        piVar3 = piVar3 + -5;
      }
    }
    FUN_1058_1fac(DAT_10f8_4154);
    DAT_10f8_4154 = (undefined2 *)0x0;
  }
LAB_1090_2b09:
  if ((DAT_10f8_4de0 != 0) && (DAT_10f8_4de4 == param_1)) {
    FUN_1080_01a4(local_8,DAT_10f8_4de2,(undefined2 *)&DAT_10f8_4154,(undefined2 *)&DAT_10f8_4de0);
  }
  return;
}


