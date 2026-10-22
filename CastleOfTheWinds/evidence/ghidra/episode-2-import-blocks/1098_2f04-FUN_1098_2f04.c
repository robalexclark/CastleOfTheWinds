// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1098:2f04; signature and types are provisional.
// Calls: []
// Callers: [FUN_1098_1ffc, FUN_1098_2876]

void __stdcall16far FUN_1098_2f04(uint param_1,uint param_2)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  
  if (DAT_10d8_425a != (int *)0x0) {
    piVar1 = (int *)*DAT_10d8_425a;
    iVar2 = *piVar1;
    for (piVar3 = piVar1 + 2; piVar1 + iVar2 * 5 + 2 != piVar3; piVar3 = piVar3 + 5) {
      if ((piVar3[1] != 0x90) && (piVar3[2] == param_2)) {
        piVar3[2] = param_1 | 1;
      }
    }
  }
  if (((DAT_10d8_4ee6 != 0) && (DAT_10d8_4ee8 != 0x90)) && (DAT_10d8_4eea == param_2)) {
    DAT_10d8_4eea = param_1 | 1;
  }
  return;
}


