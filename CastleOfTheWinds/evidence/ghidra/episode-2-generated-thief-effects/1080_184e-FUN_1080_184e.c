// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1080:184e; signature and types are provisional.
// Calls: [FUN_1040_031a]
// Callers: [FUN_1080_1880]

undefined4 __stdcall16far FUN_1080_184e(int param_1)

{
  int iVar1;
  
  iVar1 = FUN_1040_031a(0x14);
  return CONCAT22((int)((ulong)((long)param_1 * 0x14) >> 0x10),
                  (uint)*(byte *)(iVar1 + (int)((long)param_1 * 0x14) + 0xc5c));
}


