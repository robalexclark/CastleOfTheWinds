// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:12a2; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_131e, FUN_1068_070a]

int __cdecl16far FUN_1040_12a2(void)

{
  int iVar1;
  int iVar2;
  char cVar3;
  
  iVar1 = (DAT_10d8_4d66 + -1) * DAT_10d8_00ae;
  iVar2 = iVar1 + 0x1e;
  for (cVar3 = (char)DAT_10d8_4e0a; cVar3 != '\0'; cVar3 = cVar3 + -1) {
    iVar2 = iVar2 << 1;
  }
  return iVar2 - (iVar1 + 0x28);
}


