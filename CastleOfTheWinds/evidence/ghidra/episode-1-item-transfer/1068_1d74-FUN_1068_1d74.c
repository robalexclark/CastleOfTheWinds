// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:1d74; signature and types are provisional.
// Calls: [FUN_1058_1700]
// Callers: [FUN_1020_0ed0]

undefined2 __stdcall16far FUN_1068_1d74(int *param_1)

{
  char *pcVar1;
  uint uVar2;
  uint uVar3;
  long lVar4;
  
  uVar2 = *param_1 + 0x28;
  pcVar1 = (char *)*param_1;
  uVar3 = *(int *)(pcVar1 + 0x24) * 5 + uVar2;
  if ((*pcVar1 == '\x10') && (pcVar1[1] == '\r')) {
    lVar4 = FUN_1058_1700(param_1);
    if (lVar4 != 0) {
      return 0;
    }
  }
  else {
    for (; uVar2 < uVar3; uVar2 = uVar2 + 5) {
      if (*(int *)(uVar2 + 3) != 0) {
        return 0;
      }
    }
  }
  return 1;
}


