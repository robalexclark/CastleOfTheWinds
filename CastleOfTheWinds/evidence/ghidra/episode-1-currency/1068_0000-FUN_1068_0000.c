// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:0000; signature and types are provisional.
// Calls: [FUN_1058_1f58]
// Callers: [FUN_1068_18c4, FUN_1068_1afa, FUN_1090_1140, FUN_1058_18f6, FUN_1068_07c2]

int * __stdcall16far FUN_1068_0000(int param_1)

{
  int iVar1;
  int *piVar2;
  
                    /* Segment:    14
                       Offset:     00026300
                       Length:     1ddc
                       Min Alloc:  1ddc
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  piVar2 = (int *)FUN_1058_1f58(param_1 * 10 + 0xc,0x42);
  if (piVar2 != (int *)0x0) {
    iVar1 = *piVar2;
    *(byte *)(iVar1 + 10) = *(byte *)(iVar1 + 10) & 0xf0;
    *(uint *)(iVar1 + 10) =
         *(uint *)(iVar1 + 10) ^ (byte)((char)param_1 << 4 ^ *(byte *)(iVar1 + 10)) & 0xf0;
  }
  return piVar2;
}


