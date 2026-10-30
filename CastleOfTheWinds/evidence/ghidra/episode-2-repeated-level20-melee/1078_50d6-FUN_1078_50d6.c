// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:50d6; signature and types are provisional.
// Calls: []
// Callers: [FUN_1078_3f04, FUN_1090_3242, FUN_1078_5210, FUN_1090_3390, FUN_1090_355a, FUN_1078_3cda, FUN_1078_3e3a, FUN_1040_1db8, FUN_1090_2ffe, FUN_1078_3abe, FUN_1090_311a]

bool __stdcall16far FUN_1078_50d6(uint param_1,uint param_2,int param_3)

{
  int iVar1;
  
  iVar1 = (uint)*(byte *)(param_3 + 1) * 0x12;
  return (*(uint *)(iVar1 + 0xc9) & param_2) != 0 || (*(uint *)(iVar1 + 199) & param_1) != 0;
}


