// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:0000; signature and types are provisional.
// Calls: [FUN_1058_1f58]
// Callers: [FUN_1028_07d0, FUN_10e8_0000, FUN_10c8_0000, FUN_10c0_0000, FUN_10e0_0000, FUN_1090_18fe, FUN_10d0_0000, FUN_10f0_0000, FUN_1050_206c, FUN_10d8_0000, FUN_10a8_368c, FUN_1050_1e02, FUN_1050_1136, FUN_1050_224c, FUN_1050_1b90]

int __stdcall16far FUN_1088_0000(int *param_1)

{
  int iVar1;
  int *piVar2;
  int iVar3;
  
                    /* Segment:    18
                       Offset:     0002d650
                       Length:     256d
                       Min Alloc:  256e
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iVar1 = DAT_10f8_4960;
  iVar3 = 1;
  piVar2 = (int *)&DAT_10f8_4962;
  do {
    if (*piVar2 == 0) {
      if (DAT_10f8_4960 == 0) {
        iVar1 = FUN_1058_1f58(8,0x42);
      }
      else {
        DAT_10f8_4960 = 0;
      }
      ((undefined2 *)&DAT_10f8_4960)[iVar3] = iVar1;
      *param_1 = iVar1;
      return iVar3;
    }
    iVar3 = iVar3 + 1;
    piVar2 = piVar2 + 1;
  } while (piVar2 < (int *)&DAT_10f8_4b60);
  return 0x1000;
}


