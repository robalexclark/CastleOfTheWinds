// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:5162; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_1626, FUN_1020_1000]

undefined2 __stdcall16far FUN_1078_5162(int param_1)

{
  int iVar1;
  
  iVar1 = (uint)*(byte *)(param_1 + 1) * 0x12;
  return CONCAT11((char)((uint)iVar1 >> 8),*(undefined1 *)(iVar1 + 0xc2));
}


