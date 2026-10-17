// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1060:0000; signature and types are provisional.
// Calls: [FUN_1010_0ce0, FUN_1010_0c82]
// Callers: [FUN_1000_1e96, FUN_1060_4d72, FUN_10a8_066c, INVENTORYWNDPROC, FUN_10a8_049a, FUN_1088_02b4, FUN_1008_26ec, FUN_1000_23b4, FUN_1020_0ed0, TEXTFILEWNDPROC, TOOLBARWNDPROC, FUN_1068_0326, FUN_1000_2406, FUN_1080_118e, SPELLMENUDLGPROC, FUN_1008_18b8, FUN_1048_0e4c, FUN_1000_0000, FUN_1060_5344, FUN_1008_260c, FUN_10b0_0ba6, FUN_1008_1d4c, FUN_1060_4db6, SELECTOBJDLGPROC, REVIEWHISTORYDLGPROC, WNDPROC, FUN_1078_0808, FUN_1080_15a0, COPYRIGHTDLGPROC, FUN_1008_2242, FUN_1028_0f00, FUN_1048_0298, FUN_1098_1190, FUN_1048_0db4, ABOUTDLGPROC, FUN_10b0_01fe, FUN_1048_030c, OBJLISTWNDPROC, FUN_1058_1d72, FUN_10a8_0580, FUN_1028_04c4, FUN_1088_203c]

int __stdcall16far FUN_1060_0000(undefined2 param_1,uint param_2)

{
  int iVar1;
  undefined2 uVar2;
  
                    /* Segment:    13
                       Offset:     00020f30
                       Length:     53a0
                       Min Alloc:  53a0
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  if (param_2 < 300) {
    iVar1 = FUN_1010_0ce0(*(undefined2 *)(param_2 * 2 + 0x4594));
    uVar2 = *(undefined2 *)(param_2 * 2 + 0x4594);
  }
  else {
    iVar1 = FUN_1010_0ce0(*(undefined2 *)(param_2 * 2 + 0x4504));
    uVar2 = *(undefined2 *)(param_2 * 2 + 0x4504);
  }
  FUN_1010_0c82(param_1,0x10f8,uVar2,0x1010,iVar1 + 1);
  return iVar1 + 1;
}


