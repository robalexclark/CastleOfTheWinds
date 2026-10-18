// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1ef8; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_0a3a]

void __stdcall16far FUN_1050_1ef8(int param_1,int param_2)

{
  byte *pbVar1;
  
  if (DAT_10f8_0096 == 0x11) {
    pbVar1 = (byte *)(*(int *)*(undefined2 *)
                               (*(int *)*(undefined2 *)
                                         (*(int *)((undefined2 *)&DAT_10f8_4960)
                                                  [*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xda7)
                                                  ] + 2) + 0x2b) + 8);
    *pbVar1 = *pbVar1 | 8;
  }
  return;
}


