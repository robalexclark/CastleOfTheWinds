// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:0000; signature and types are provisional.
// Calls: [FUN_1040_1f56]
// Callers: [FUN_10d0_07aa, FUN_10b8_0000, FUN_1038_1f24, FUN_1078_3abe, FUN_1038_2012, FUN_1038_24ce, FUN_1050_0ab2, FUN_1038_1350, FUN_1038_22ee, FUN_10a8_0000, FUN_1090_364a, FUN_1038_1da4, FUN_10b0_0000]

int __stdcall16far FUN_1070_0000(int *param_1)

{
  int iVar1;
  int *piVar2;
  int iVar3;
  
                    /* Segment:    15
                       Offset:     00029d40
                       Length:     2a62
                       Min Alloc:  2a62
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iVar1 = DAT_10d8_4a66;
  iVar3 = 1;
  piVar2 = (int *)&DAT_10d8_4a68;
  do {
    if (*piVar2 == 0) {
      if (DAT_10d8_4a66 == 0) {
        iVar1 = FUN_1040_1f56(8,0x42);
      }
      else {
        DAT_10d8_4a66 = 0;
      }
      ((undefined2 *)&DAT_10d8_4a66)[iVar3] = iVar1;
      *param_1 = iVar1;
      return iVar3;
    }
    iVar3 = iVar3 + 1;
    piVar2 = piVar2 + 1;
  } while (piVar2 < (int *)&DAT_10d8_4c66);
  return 0x1000;
}


