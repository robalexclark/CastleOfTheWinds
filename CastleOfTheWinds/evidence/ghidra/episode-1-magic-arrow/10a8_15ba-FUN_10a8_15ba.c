// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:15ba; signature and types are provisional.
// Calls: []
// Callers: [FUN_10a8_13fe]

bool __stdcall16far FUN_10a8_15ba(int param_1,int param_2)

{
  uint uVar1;
  bool bVar2;
  
  uVar1 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xce4);
  if (uVar1 == 0) {
    bVar2 = false;
  }
  else {
    bVar2 = *(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[uVar1] != 0;
  }
  return bVar2;
}


