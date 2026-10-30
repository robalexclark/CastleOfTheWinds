// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1c6a; signature and types are provisional.
// Calls: []
// Callers: [FUN_1078_1d60]

int __stdcall16far FUN_1040_1c6a(uint param_1)

{
  int iVar1;
  
  iVar1 = 0;
  for (; param_1 != 0; param_1 = param_1 & param_1 - 1) {
    iVar1 = iVar1 + 1;
  }
  return iVar1;
}


