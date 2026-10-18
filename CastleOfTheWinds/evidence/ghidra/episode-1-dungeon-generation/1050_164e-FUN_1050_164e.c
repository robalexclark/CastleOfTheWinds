// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:164e; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_15e8]

undefined2 __stdcall16far FUN_1050_164e(int param_1,int param_2,int param_3,int param_4)

{
  char *pcVar1;
  int iVar2;
  int local_c;
  int local_a;
  
  param_2 = param_2 + param_4;
  param_1 = param_1 + param_3;
  if (1 < param_4) {
    param_4 = param_4 + -1;
  }
  if (1 < param_3) {
    param_3 = param_3 + -1;
  }
  if (param_2 < DAT_10f8_0480 + -1) {
    param_2 = param_2 + 1;
  }
  if (param_1 < DAT_10f8_0482 + -1) {
    param_1 = param_1 + 1;
  }
  local_c = param_4 + -1;
  if (local_c <= param_2) {
    local_a = local_c * 0x40;
    do {
      iVar2 = param_3 + -1;
      if (iVar2 <= param_1) {
        pcVar1 = (char *)((local_a + iVar2) * 3 + 0xce2);
        do {
          if (*pcVar1 != '\0') {
            return 0;
          }
          pcVar1 = pcVar1 + 3;
          iVar2 = iVar2 + 1;
        } while (iVar2 <= param_1);
      }
      local_a = local_a + 0x40;
      local_c = local_c + 1;
    } while (local_c <= param_2);
  }
  return 1;
}


