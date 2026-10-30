// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1080:1bb8; signature and types are provisional.
// Calls: [FUN_1080_1bf0]
// Callers: [FUN_1068_070a]

void __stdcall16far FUN_1080_1bb8(undefined2 param_1,undefined2 param_2)

{
  int unaff_BP;
  uint local_8;
  uint local_6 [3];
  
  local_6[2] = unaff_BP + 1;
  local_6[1] = 0x10d8;
  local_6[0] = (uint)DAT_10d8_4e22;
  local_8 = (uint)DAT_10d8_4e23;
  FUN_1080_1bf0(&local_8,local_6,param_1,param_2);
  return;
}


