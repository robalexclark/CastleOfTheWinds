// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:0f54; signature and types are provisional.
// Calls: [FUN_1068_1094]
// Callers: [FUN_1040_0bb6]

void __cdecl16far FUN_1040_0f54(void)

{
  int iVar1;
  char *pcVar2;
  int iVar3;
  
  iVar3 = 0;
  pcVar2 = (char *)&DAT_10d8_4dfa;
  do {
    if (*pcVar2 < '\0') {
      iVar1 = -(int)*pcVar2;
      if (*pcVar2 != -5 && 4 < iVar1) {
        iVar1 = 5;
      }
      FUN_1068_1094(0,2,iVar1,iVar3 + 4);
    }
    iVar3 = iVar3 + 1;
    pcVar2 = pcVar2 + 1;
  } while (pcVar2 < (char *)&DAT_10d8_4dfe);
  return;
}


