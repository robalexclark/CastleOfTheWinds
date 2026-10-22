// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1098:0000; signature and types are provisional.
// Calls: [FUN_1010_0c82, FUN_1058_1f58]
// Callers: [FUN_1098_0e20]

undefined2 * __stdcall16far FUN_1098_0000(int param_1)

{
  int iVar1;
  int iVar2;
  undefined2 *puVar3;
  
                    /* Segment:    20
                       Offset:     00033320
                       Length:     13d0
                       Min Alloc:  13d0
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iVar1 = *(int *)(param_1 * 2 + 0xa96);
  iVar2 = (uint)*(byte *)(iVar1 + 0x12) * 4 + 0x22;
  puVar3 = (undefined2 *)FUN_1058_1f58(iVar2,0x42);
  if (puVar3 != (undefined2 *)0x0) {
    FUN_1010_0c82(*puVar3,0x10f8,iVar1,0x1058,iVar2);
  }
  return puVar3;
}


