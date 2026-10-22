// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:2f8c; signature and types are provisional.
// Calls: []
// Callers: [FUN_1098_2876, FUN_1098_1ffc]

void __cdecl16far FUN_1098_2f8c(void)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  
  if (DAT_10d8_425a != (int *)0x0) {
    piVar1 = (int *)*DAT_10d8_425a;
    iVar2 = *piVar1;
    for (piVar3 = piVar1 + 2; piVar1 + iVar2 * 5 + 2 != piVar3; piVar3 = piVar3 + 5) {
      if (piVar3[1] != 0x90) {
        *(byte *)(piVar3 + 2) = *(byte *)(piVar3 + 2) & 0xfe;
      }
    }
  }
  if ((DAT_10d8_4ee6 != 0) && (DAT_10d8_4ee8 != 0x90)) {
    DAT_10d8_4eea._0_1_ = (byte)DAT_10d8_4eea & 0xfe;
  }
  return;
}


