// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1048:0000; signature and types are provisional.
// Calls: [FUN_1010_0c82, FUN_1010_0ce0]
// Callers: [FUN_1000_0000, FUN_1030_030c, FUN_1098_01fe, FUN_1048_5018, FUN_1048_55b2, FUN_10d0_0eda, FUN_1000_238c, FUN_1030_0cf4, FUN_10d0_049e, FUN_1008_1d4c, WNDPROC, FUN_1048_4fd4, FUN_1070_02e4, FUN_1068_1094, SPELLMENUDLGPROC, FUN_1008_18b8, FUN_1000_23de, FUN_1030_0d8c, FUN_1050_0326, REVIEWHISTORYDLGPROC, FUN_1000_1e7a, FUN_1070_20ea, COPYRIGHTDLGPROC, FUN_1090_066c, FUN_1008_2242, FUN_1098_0ba6, FUN_1080_1bf0, ABOUTDLGPROC, TEXTFILEWNDPROC, FUN_1090_049a, FUN_1008_260c, FUN_1090_0580, FUN_1008_26ec, SELECTOBJDLGPROC, FUN_1068_14a6, FUN_10c8_0ed2, OBJLISTWNDPROC, FUN_1030_0298, TOOLBARWNDPROC, FUN_1040_1d70, FUN_1060_0808, INVENTORYWNDPROC]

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


