// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:1112; signature and types are provisional.
// Calls: [FUN_1080_0000, FUN_1080_070a]
// Callers: [FUN_10a8_01e0]

void __stdcall16far FUN_10a8_1112(int param_1)

{
  int iVar1;
  
  FUN_1080_070a(1,0,0,0,1,0x5d);
  iVar1 = DAT_10f8_4d04;
  if (param_1 == 0) {
    iVar1 = 0;
  }
  FUN_1080_0000(0,0,0xffff,0x5d,iVar1 + 0xf,(undefined2 *)&DAT_10f8_4ce6,
                (undefined2 *)&DAT_10f8_4e1e);
  return;
}


