// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1d8c; signature and types are provisional.
// Calls: [FUN_1040_16fe]
// Callers: [FUN_10c8_0ed2]

undefined2 __stdcall16far FUN_1050_1d8c(int *param_1)

{
  char *pcVar1;
  uint uVar2;
  uint uVar3;
  long lVar4;
  
  uVar2 = *param_1 + 0x28;
  pcVar1 = (char *)*param_1;
  uVar3 = *(int *)(pcVar1 + 0x24) * 5 + uVar2;
  if ((*pcVar1 == '\x10') && (pcVar1[1] == '\r')) {
    lVar4 = FUN_1040_16fe(param_1);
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


