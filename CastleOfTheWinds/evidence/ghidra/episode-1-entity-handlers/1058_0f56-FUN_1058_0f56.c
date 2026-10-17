// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:0f56; signature and types are provisional.
// Calls: [FUN_1080_118e]
// Callers: [FUN_1058_0bb0, FUN_1088_0b70]

void __cdecl16far FUN_1058_0f56(void)

{
  int iVar1;
  char *pcVar2;
  int iVar3;
  
  iVar3 = 0;
  pcVar2 = (char *)&DAT_10f8_4cf4;
  do {
    if (*pcVar2 < '\0') {
      iVar1 = -(int)*pcVar2;
      if (*pcVar2 != -5 && 4 < iVar1) {
        iVar1 = 5;
      }
      FUN_1080_118e(0,2,iVar1,iVar3 + 4);
    }
    iVar3 = iVar3 + 1;
    pcVar2 = pcVar2 + 1;
  } while (pcVar2 < (char *)&DAT_10f8_4cf8);
  return;
}


