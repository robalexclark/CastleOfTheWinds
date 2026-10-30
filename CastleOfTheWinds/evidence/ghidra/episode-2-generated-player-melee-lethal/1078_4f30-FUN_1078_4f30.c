// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:4f30; signature and types are provisional.
// Calls: [FUN_1040_1faa, FUN_1068_01a4, FUN_1010_0932]
// Callers: [FUN_1028_1608, FUN_1090_3242]

void __stdcall16far FUN_1078_4f30(int param_1)

{
  int *piVar1;
  int unaff_BP;
  int *piVar2;
  int *piVar3;
  undefined1 local_8 [2];
  int *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (DAT_10d8_425a != (undefined2 *)0x0) {
    local_6 = (int *)*DAT_10d8_425a;
    piVar2 = local_6 + 2;
    piVar3 = local_6 + *local_6 * 5 + 2;
    while( true ) {
      do {
        for (; (piVar3 != piVar2 && (piVar2[2] != param_1)); piVar2 = piVar2 + 5) {
        }
        if (piVar3 == piVar2) goto LAB_1078_4fd3;
      } while (piVar2[1] == 0x90);
      piVar1 = local_6;
      *piVar1 = *piVar1 + -1;
      if (*piVar1 == 0) break;
      if ((int)piVar2 - (int)piVar3 != -10) {
        piVar2[5] = piVar2[5] + *piVar2;
        FUN_1010_0932(piVar2,piVar2 + 5,(((int)piVar3 - (int)piVar2) / 10) * 10 + -10);
        piVar3 = piVar3 + -5;
      }
    }
    FUN_1040_1faa(DAT_10d8_425a);
    DAT_10d8_425a = (undefined2 *)0x0;
  }
LAB_1078_4fd3:
  if ((DAT_10d8_4ee6 != 0) && (DAT_10d8_4eea == param_1)) {
    FUN_1068_01a4(local_8,DAT_10d8_4ee8,(undefined2 *)&DAT_10d8_425a,(undefined2 *)&DAT_10d8_4ee6);
  }
  return;
}


