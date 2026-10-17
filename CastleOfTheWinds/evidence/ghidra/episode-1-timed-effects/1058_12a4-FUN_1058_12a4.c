// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:12a4; signature and types are provisional.
// Calls: []
// Callers: [FUN_1080_070a, FUN_1058_1320]

int __cdecl16far FUN_1058_12a4(void)

{
  int iVar1;
  int iVar2;
  char cVar3;
  
  iVar1 = (DAT_10f8_4c60 + -1) * DAT_10f8_00ae;
  iVar2 = iVar1 + 0x1e;
  for (cVar3 = (char)DAT_10f8_4d04; cVar3 != '\0'; cVar3 = cVar3 + -1) {
    iVar2 = iVar2 << 1;
  }
  return iVar2 - (iVar1 + 0x28);
}


