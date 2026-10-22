// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1080:0000; signature and types are provisional.
// Calls: [FUN_1010_0c82, FUN_1040_1f56]
// Callers: [FUN_1080_1880]

undefined2 * __stdcall16far FUN_1080_0000(int param_1)

{
  int iVar1;
  int iVar2;
  undefined2 *puVar3;
  
                    /* Segment:    17
                       Offset:     000326d0
                       Length:     1e30
                       Min Alloc:  1e30
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  iVar1 = *(int *)(param_1 * 2 + 0x11b8);
  iVar2 = (uint)*(byte *)(iVar1 + 0x12) * 4 + 0x22;
  puVar3 = (undefined2 *)FUN_1040_1f56(iVar2,0x42);
  if (puVar3 != (undefined2 *)0x0) {
    FUN_1010_0c82(*puVar3,0x10d8,iVar1,0x1040,iVar2);
  }
  return puVar3;
}


