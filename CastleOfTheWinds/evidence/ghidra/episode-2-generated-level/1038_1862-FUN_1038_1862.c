// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:1862; signature and types are provisional.
// Calls: []
// Callers: [FUN_1038_17fc]

undefined2 __stdcall16far FUN_1038_1862(int param_1,int param_2,int param_3,int param_4)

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
  if (param_2 < DAT_10d8_0388 + -1) {
    param_2 = param_2 + 1;
  }
  if (param_1 < DAT_10d8_038a + -1) {
    param_1 = param_1 + 1;
  }
  local_c = param_4 + -1;
  if (local_c <= param_2) {
    local_a = local_c * 0x40;
    do {
      iVar2 = param_3 + -1;
      if (iVar2 <= param_1) {
        pcVar1 = (char *)((local_a + iVar2) * 3 + 0xcf2);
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


