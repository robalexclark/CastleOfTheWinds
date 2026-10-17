// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:0000; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_09c4, FUN_1088_0196, FUN_1040_15e4, FUN_10a8_3266]

void __stdcall16far FUN_1090_0000(int param_1)

{
  int *piVar1;
  int *piVar2;
  int *piVar3;
  uint uVar4;
  int iVar5;
  int *piVar6;
  int *piVar7;
  
                    /* Segment:    19
                       Offset:     0002fd60
                       Length:     3525
                       Min Alloc:  3526
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  if (DAT_10f8_4eba != (undefined2 *)0x0) {
    piVar3 = (int *)*DAT_10f8_4eba;
    for (piVar7 = piVar3 + 2; piVar7 < piVar3 + *piVar3 + 2; piVar7 = piVar7 + 1) {
      if (*piVar7 == param_1) {
        piVar6 = piVar7;
        for (uVar4 = (uint)((int)(piVar3 + *piVar3 + 2) + (-2 - (int)piVar7)) >> 1;
            piVar6 = piVar6 + 1, uVar4 != 0; uVar4 = uVar4 - 1) {
          piVar2 = piVar7;
          piVar7 = piVar7 + 1;
          *piVar2 = *piVar6;
        }
        for (iVar5 = 0; iVar5 != 0; iVar5 = iVar5 + -1) {
          piVar1 = piVar7;
          piVar7 = (int *)((int)piVar7 + 1);
          piVar2 = piVar6;
          piVar6 = (int *)((int)piVar6 + 1);
          *(char *)piVar1 = (char)*piVar2;
        }
        *piVar3 = *piVar3 + -1;
        return;
      }
    }
  }
  return;
}


