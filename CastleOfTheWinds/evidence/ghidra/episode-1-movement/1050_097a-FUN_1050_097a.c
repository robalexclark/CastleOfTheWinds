// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:097a; signature and types are provisional.
// Calls: []
// Callers: [FUN_1088_0b70, FUN_1040_0000]

int __stdcall16far FUN_1050_097a(char param_1,char param_2)

{
  char *pcVar1;
  int iVar2;
  
  iVar2 = 0;
  pcVar1 = (char *)(DAT_10f8_0096 * 0x24 + 0x3d92);
  while ((*pcVar1 != param_2 || (pcVar1[1] != param_1))) {
    pcVar1 = pcVar1 + 4;
    iVar2 = iVar2 + 1;
    if (5 < iVar2) {
      return -1;
    }
  }
  return iVar2;
}


