// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10c8:1b54; signature and types are provisional.
// Calls: [FUN_10c8_1aca, FUN_10c8_1b84]
// Callers: [FUN_10c8_0ed2, FUN_1050_1538]

void __cdecl16far FUN_10c8_1b54(void)

{
  int iVar1;
  
  iVar1 = 0;
  if (0 < DAT_10d8_4dc2) {
    do {
      FUN_10c8_1aca(iVar1);
      iVar1 = iVar1 + 1;
    } while (iVar1 < DAT_10d8_4dc2);
  }
  FUN_10c8_1b84();
  return;
}


