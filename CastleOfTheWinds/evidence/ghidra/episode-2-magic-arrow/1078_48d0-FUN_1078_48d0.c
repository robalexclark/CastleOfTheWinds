// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:48d0; signature and types are provisional.
// Calls: []
// Callers: [FUN_1078_440c, FUN_1068_070a, FUN_1070_0c64, FUN_1090_0808]

undefined2 __stdcall16far FUN_1078_48d0(uint param_1)

{
  int iVar1;
  undefined2 uVar2;
  
  iVar1 = *(int *)(param_1 * 2 + 0x73);
  if ((((iVar1 == -1) || (param_1 < 5)) ||
      ((1 < param_1 - 5 && param_1 != 7 &&
       ((param_1 - 7 < 8 || (2 < param_1 - 0xf && param_1 != 0x12)))))) ||
     (*(int *)((undefined1 *)&DAT_10d8_4a1e + iVar1 * 2) < 1)) {
    uVar2 = 0;
  }
  else {
    uVar2 = 1;
  }
  return uVar2;
}


