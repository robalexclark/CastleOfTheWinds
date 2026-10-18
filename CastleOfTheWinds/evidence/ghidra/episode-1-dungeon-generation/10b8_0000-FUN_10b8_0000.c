// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b8:0000; signature and types are provisional.
// Calls: [FUN_1058_1f58, FUN_1010_0c82]
// Callers: [FUN_1050_1f42]

undefined2 * __stdcall16far FUN_10b8_0000(int param_1)

{
  int iVar1;
  undefined2 *puVar2;
  
                    /* Segment:    24
                       Offset:     0003de10
                       Length:     0793
                       Min Alloc:  0794
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iVar1 = param_1 * 0x19 + 0x6e;
  puVar2 = (undefined2 *)FUN_1058_1f58(0x19,0x42);
  FUN_1010_0c82(*puVar2,0x10f8,iVar1);
  return puVar2;
}


