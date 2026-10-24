// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:5004; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_1db8]

undefined2 __stdcall16far FUN_1078_5004(int param_1)

{
  int *piVar1;
  int *piVar2;
  undefined2 uVar3;
  
  if ((DAT_10d8_4ee6 == 0) || (DAT_10d8_4eea != param_1)) {
    if (DAT_10d8_425a != (int *)0x0) {
      piVar1 = (int *)*DAT_10d8_425a;
      for (piVar2 = piVar1 + 2; (piVar1 + *piVar1 * 5 + 2 != piVar2 && (piVar2[2] != param_1));
          piVar2 = piVar2 + 5) {
      }
      if (piVar1 + *piVar1 * 5 + 2 != piVar2) goto LAB_1078_5065;
    }
    uVar3 = 0;
  }
  else {
LAB_1078_5065:
    uVar3 = 1;
  }
  return uVar3;
}


