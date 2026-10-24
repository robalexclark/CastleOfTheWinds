// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:0000; signature and types are provisional.
// Calls: []
// Callers: [FUN_1070_01c6, FUN_1028_1608, FUN_1090_3242, FUN_1038_0bf6]

void __stdcall16far FUN_1078_0000(int param_1)

{
  int *piVar1;
  int *piVar2;
  int *piVar3;
  uint uVar4;
  int iVar5;
  int *piVar6;
  int *piVar7;
  
                    /* Segment:    16
                       Offset:     0002c940
                       Length:     5c72
                       Min Alloc:  5c72
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  if (DAT_10d8_4fd2 != (undefined2 *)0x0) {
    piVar3 = (int *)*DAT_10d8_4fd2;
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


