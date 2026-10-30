// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:14f4; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_1438, FUN_1050_1362, FUN_10c8_0ed2]

undefined2 __stdcall16far FUN_1050_14f4(int param_1,undefined2 *param_2)

{
  if (param_1 == 2) {
    if (*(char *)*param_2 != '\x06') {
      return 0;
    }
  }
  else {
    if (param_1 == 7) {
      return 0;
    }
    if ((param_1 == 4) && (*(char *)*param_2 != '\x0f')) {
      return 0;
    }
  }
  return 1;
}


