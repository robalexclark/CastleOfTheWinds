// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10a0:0000; signature and types are provisional.
// Calls: [FUN_1040_1f56, FUN_1010_0c82]
// Callers: [FUN_1038_21c4]

undefined2 * __stdcall16far FUN_10a0_0000(int param_1)

{
  int iVar1;
  undefined2 *puVar2;
  
                    /* Segment:    21
                       Offset:     0003dd60
                       Length:     0823
                       Min Alloc:  0824
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iVar1 = param_1 * 0x19 + 0x6e;
  puVar2 = (undefined2 *)FUN_1040_1f56(0x19,0x42);
  FUN_1010_0c82(*puVar2,0x10d8,iVar1);
  return puVar2;
}


