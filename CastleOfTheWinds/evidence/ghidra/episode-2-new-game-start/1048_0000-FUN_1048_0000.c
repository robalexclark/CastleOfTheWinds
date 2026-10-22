// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1048:0000; signature and types are provisional.
// Calls: [FUN_1010_0ce0, FUN_1010_0c82]
// Callers: [FUN_1090_049a, FUN_10d0_049e, FUN_1008_1d4c, FUN_1048_5018, COPYRIGHTDLGPROC, SELECTOBJDLGPROC, FUN_1008_260c, FUN_1060_0808, FUN_1070_20ea, FUN_1000_1e7a, FUN_1090_0580, FUN_1090_066c, FUN_1098_0ba6, FUN_1080_1bf0, FUN_1008_26ec, FUN_1000_0000, FUN_1040_1d70, OBJLISTWNDPROC, WNDPROC, FUN_1000_23de, FUN_1068_14a6, REVIEWHISTORYDLGPROC, FUN_1098_01fe, TOOLBARWNDPROC, FUN_1050_0326, SPELLMENUDLGPROC, FUN_1030_0298, TEXTFILEWNDPROC, FUN_1030_030c, FUN_1030_0d8c, FUN_1048_4fd4, FUN_1000_238c, FUN_1070_02e4, FUN_1008_2242, FUN_1008_18b8, FUN_1030_0cf4, INVENTORYWNDPROC, FUN_10c8_0ed2, FUN_1048_55b2, FUN_1068_1094, ABOUTDLGPROC, FUN_10d0_0eda]

int __stdcall16far FUN_1048_0000(undefined2 param_1,uint param_2)

{
  int iVar1;
  undefined2 uVar2;
  
                    /* Segment:    10
                       Offset:     0001d4c0
                       Length:     560e
                       Min Alloc:  560e
                       Flags:      1d10
                           Code
                           Discardable
                           Moveable
                           LoadOnCall
                           Impure (Non-shareable)
                        */
  if (param_2 < 300) {
    iVar1 = FUN_1010_0ce0(*(undefined2 *)(param_2 * 2 + 0x47f5));
    uVar2 = *(undefined2 *)(param_2 * 2 + 0x47f5);
  }
  else {
    iVar1 = FUN_1010_0ce0(*(undefined2 *)(param_2 * 2 + 0x4765));
    uVar2 = *(undefined2 *)(param_2 * 2 + 0x4765);
  }
  FUN_1010_0c82(param_1,0x10d8,uVar2,0x1010,iVar1 + 1);
  return iVar1 + 1;
}


