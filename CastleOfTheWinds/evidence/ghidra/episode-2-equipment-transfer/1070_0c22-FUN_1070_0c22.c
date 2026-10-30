// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:0c22; signature and types are provisional.
// Calls: []
// Callers: [FUN_10d0_0eda, FUN_10c8_0ed2]

undefined1 __stdcall16far FUN_1070_0c22(undefined2 param_1,int param_2)

{
  undefined1 uVar1;
  
  if (DAT_10d8_04d2 == 0xb) {
    if (param_2 == 0x12) {
      uVar1 = 0;
    }
    else {
      uVar1 = 1;
    }
  }
  else {
    uVar1 = *(undefined1 *)(DAT_10d8_04d2 * 0x16 + param_2 + 0xb2);
  }
  return uVar1;
}


