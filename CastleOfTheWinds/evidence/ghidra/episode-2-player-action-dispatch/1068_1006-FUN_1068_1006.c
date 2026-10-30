// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:1006; signature and types are provisional.
// Calls: [FUN_1010_0932]
// Callers: [FUN_1068_070a]

void __stdcall16far FUN_1068_1006(int param_1)

{
  int iVar1;
  int *piVar2;
  
  piVar2 = (int *)&DAT_10d8_4e76;
  iVar1 = DAT_10d8_4e76;
  while (iVar1 != param_1) {
    piVar2 = piVar2 + 3;
    iVar1 = *piVar2;
  }
  FUN_1010_0932(piVar2,piVar2 + 3,(((int)(undefined2 *)&DAT_10d8_4e76 - (int)piVar2) / 6 + 3) * 6);
  DAT_10d8_4e2c = DAT_10d8_4e2c + -1;
  return;
}


