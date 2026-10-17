// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:0ab6; signature and types are provisional.
// Calls: [FUN_1040_113e]
// Callers: [FUN_1000_1e96]

void __cdecl16far FUN_1088_0ab6(void)

{
  undefined2 uVar1;
  
  uVar1 = DAT_10f8_3cfc;
  *(undefined2 *)(DAT_10f8_05ae * 0xe + 0x524) = DAT_10f8_3cfa;
  *(undefined2 *)(DAT_10f8_05ae * 0xe + 0x526) = uVar1;
  DAT_10f8_05ae = 0xffff;
  *(undefined2 *)
   (*(int *)((undefined2 *)&DAT_10f8_4960)
            [*(byte *)(((uint)DAT_10f8_4d1c * 0x40 + (uint)DAT_10f8_4d1d) * 3 + 0xce4)] + 2) =
       DAT_10f8_05b0;
  DAT_10f8_032c = FUN_1040_113e(DAT_10f8_4d1f,DAT_10f8_4d1e);
  return;
}


