// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1c94; signature and types are provisional.
// Calls: []
// Callers: [FUN_1078_1d60]

int __stdcall16far FUN_1040_1c94(int param_1,uint param_2)

{
  uint uVar1;
  undefined2 local_6;
  
  local_6 = -1;
  uVar1 = 1;
  while (param_1 != 0) {
    if ((param_2 & uVar1) != 0) {
      param_1 = param_1 + -1;
    }
    local_6 = local_6 + 1;
    uVar1 = uVar1 << 1;
  }
  return local_6;
}


