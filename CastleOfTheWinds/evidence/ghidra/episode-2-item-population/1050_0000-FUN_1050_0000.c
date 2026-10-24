// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:0000; signature and types are provisional.
// Calls: [FUN_1040_1f56]
// Callers: [FUN_1078_2206, FUN_1050_1b10, FUN_1040_18f4, FUN_1050_18da, FUN_1050_07c0]

int * __stdcall16far FUN_1050_0000(int param_1)

{
  int iVar1;
  int *piVar2;
  
                    /* Segment:    11
                       Offset:     00022b00
                       Length:     1df4
                       Min Alloc:  1df4
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  piVar2 = (int *)FUN_1040_1f56(param_1 * 10 + 0xc,0x42);
  if (piVar2 != (int *)0x0) {
    iVar1 = *piVar2;
    *(byte *)(iVar1 + 10) = *(byte *)(iVar1 + 10) & 0xf0;
    *(uint *)(iVar1 + 10) =
         *(uint *)(iVar1 + 10) ^ (byte)((char)param_1 << 4 ^ *(byte *)(iVar1 + 10)) & 0xf0;
  }
  return piVar2;
}


