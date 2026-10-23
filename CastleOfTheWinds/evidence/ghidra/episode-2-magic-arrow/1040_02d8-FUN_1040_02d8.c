// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:02d8; signature and types are provisional.
// Calls: []
// Callers: [FUN_1028_0b12, FUN_1028_0d36, FUN_1028_09f8, FUN_1020_081e, FUN_1028_08b2, FUN_1090_0808]

undefined2 __stdcall16far FUN_1040_02d8(int param_1,int param_2)

{
  undefined2 uVar1;
  uint uVar2;
  
  uVar2 = (int)((uint)DAT_10d8_4e22 - param_2) >> 0xf;
  if (((int)(((uint)DAT_10d8_4e22 - param_2 ^ uVar2) - uVar2) < 2) &&
     (uVar2 = (int)((uint)DAT_10d8_4e23 - param_1) >> 0xf,
     (int)(((uint)DAT_10d8_4e23 - param_1 ^ uVar2) - uVar2) < 2)) {
    uVar1 = 1;
  }
  else {
    uVar1 = 0;
  }
  return uVar1;
}


