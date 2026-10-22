// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:0b5c; signature and types are provisional.
// Calls: [FUN_1010_21a4]
// Callers: [FUN_1078_440c]

void __stdcall16far FUN_1010_0b5c(undefined2 *param_1)

{
  undefined2 uVar1;
  undefined2 uVar2;
  
  uVar2 = param_1[1];
  uVar1 = FUN_1010_21a4();
  *param_1 = uVar1;
  param_1[1] = uVar2;
  return;
}


