// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1020:0cea; signature and types are provisional.
// Calls: []
// Callers: [FUN_1020_0ed0]

undefined2 __stdcall16far FUN_1020_0cea(int *param_1,int *param_2)

{
  while( true ) {
    if (param_1 == (int *)0x0) {
      return 0;
    }
    if (param_1 == param_2) break;
    param_1 = (int *)*(undefined2 *)(*param_1 + 10);
  }
  return 1;
}


