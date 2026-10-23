// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:136c; signature and types are provisional.
// Calls: [FUN_1018_01b2]
// Callers: [FUN_1090_01e0]

void __cdecl16far FUN_1090_136c(void)

{
  byte *pbVar1;
  int *piVar2;
  
  piVar2 = (int *)FUN_1018_01b2(0x19);
  if ((piVar2 != (int *)0x0) && ((*(byte *)(*piVar2 + 9) & 6) == 4)) {
    pbVar1 = (byte *)(*piVar2 + 9);
    *pbVar1 = *pbVar1 | 7;
  }
  return;
}


