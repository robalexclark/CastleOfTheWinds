// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:12e2; signature and types are provisional.
// Calls: []
// Callers: [FUN_1080_070a, FUN_1058_14f8]

int __cdecl16far FUN_1058_12e2(void)

{
  int iVar1;
  char cVar2;
  int iVar3;
  
  iVar1 = (DAT_10f8_4c60 + -1) * DAT_10f8_00ae;
  iVar3 = iVar1 + 0x1e;
  cVar2 = (char)DAT_10f8_4d04;
  while (cVar2 = cVar2 + -1, cVar2 != '\0') {
    iVar3 = iVar3 << 1;
  }
  return iVar3 - (iVar1 + 0x28);
}


