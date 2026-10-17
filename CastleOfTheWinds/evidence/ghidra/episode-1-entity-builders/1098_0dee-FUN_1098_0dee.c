// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1098:0dee; signature and types are provisional.
// Calls: [FUN_1058_0314]
// Callers: [FUN_1098_0e20]

undefined4 __stdcall16far FUN_1098_0dee(int param_1)

{
  int iVar1;
  
  iVar1 = FUN_1058_0314(0x14);
  return CONCAT22((int)((ulong)((long)param_1 * 0x14) >> 0x10),
                  (uint)*(byte *)(iVar1 + (int)((long)param_1 * 0x14) + 0x720));
}


