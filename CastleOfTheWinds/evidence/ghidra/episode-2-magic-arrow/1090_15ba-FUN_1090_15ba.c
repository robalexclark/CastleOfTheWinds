// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:15ba; signature and types are provisional.
// Calls: []
// Callers: [FUN_1090_13fe]

bool __stdcall16far FUN_1090_15ba(int param_1,int param_2)

{
  uint uVar1;
  bool bVar2;
  
  uVar1 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xcf4);
  if (uVar1 == 0) {
    bVar2 = false;
  }
  else {
    bVar2 = *(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[uVar1] != 0;
  }
  return bVar2;
}


