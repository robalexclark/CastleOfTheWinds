// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:1058; signature and types are provisional.
// Calls: []
// Callers: [FUN_1068_070a]

void __stdcall16far FUN_1068_1058(undefined2 param_1,undefined2 param_2,undefined2 param_3)

{
  int iVar1;
  int iVar2;
  
  iVar1 = DAT_10d8_4e2c * 6;
  iVar2 = DAT_10d8_4e2c * 3;
  DAT_10d8_4e2c = DAT_10d8_4e2c + 1;
  ((undefined2 *)&DAT_10d8_4e76)[iVar2] = param_3;
  *(undefined2 *)((undefined1 *)&DAT_10d8_4e78 + iVar1) = param_1;
  *(undefined2 *)(iVar1 + 0x4e7a) = param_2;
  return;
}


