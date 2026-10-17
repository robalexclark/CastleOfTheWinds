// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:14de; signature and types are provisional.
// Calls: []
// Callers: [FUN_1020_0ed0, FUN_1068_134c, FUN_1068_1422]

undefined2 __stdcall16far FUN_1068_14de(int param_1,undefined2 *param_2)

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


