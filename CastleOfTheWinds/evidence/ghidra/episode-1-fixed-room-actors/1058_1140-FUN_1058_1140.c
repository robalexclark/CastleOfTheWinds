// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1140; signature and types are provisional.
// Calls: []
// Callers: [FUN_1090_17c6, FUN_1090_2044, FUN_1090_1e62, FUN_1090_27de, FUN_1090_15d4, FUN_1090_0874, FUN_1090_14b2, FUN_1090_18fe]

int __stdcall16far FUN_1058_1140(int param_1,uint param_2)

{
  int iVar1;
  
  iVar1 = (int)(((ulong)*(byte *)(param_1 + 7) * (ulong)param_2 & 0xffff) /
               (ulong)*(byte *)(param_1 + 6));
  return (iVar1 - 1U & ~-(uint)(iVar1 == 0)) + 1;
}


