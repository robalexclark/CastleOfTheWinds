// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:0bac; signature and types are provisional.
// Calls: []
// Callers: [FUN_1070_0c64, FUN_1028_0000]

int __stdcall16far FUN_1038_0bac(char param_1,char param_2)

{
  char *pcVar1;
  int iVar2;
  
  iVar2 = 0;
  pcVar1 = (char *)(DAT_10d8_0096 * 0x24 + 0x3da2);
  while ((*pcVar1 != param_2 || (pcVar1[1] != param_1))) {
    pcVar1 = pcVar1 + 4;
    iVar2 = iVar2 + 1;
    if (5 < iVar2) {
      return -1;
    }
  }
  return iVar2;
}


