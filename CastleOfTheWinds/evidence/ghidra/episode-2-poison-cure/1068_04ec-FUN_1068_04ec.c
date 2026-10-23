// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:04ec; signature and types are provisional.
// Calls: [FUN_1010_0932, FUN_1040_1faa]
// Callers: [FUN_1068_070a]

undefined2 __stdcall16far FUN_1068_04ec(int *param_1,int param_2,int *param_3)

{
  int *piVar1;
  int *piVar2;
  int *piVar3;
  int *piVar4;
  
  if (*param_3 != 0) {
    piVar2 = (int *)*(undefined2 *)*param_3;
    piVar4 = piVar2 + *piVar2 * 5 + 2;
    for (piVar3 = piVar2 + 2; (piVar4 != piVar3 && (piVar3[1] != param_2)); piVar3 = piVar3 + 5) {
    }
    if (piVar4 != piVar3) {
      *param_1 = *piVar3;
      piVar1 = piVar2;
      *piVar1 = *piVar1 + -1;
      if (*piVar1 == 0) {
        FUN_1040_1faa(*param_3);
        *param_3 = 0;
      }
      else if ((int)piVar3 - (int)piVar4 != -10) {
        FUN_1010_0932(piVar3,piVar3 + 5,(((int)piVar4 - (int)piVar3) / 10) * 10 + -10);
      }
      return 1;
    }
  }
  return 0;
}


