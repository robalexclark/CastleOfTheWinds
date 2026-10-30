// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:01a4; signature and types are provisional.
// Calls: [FUN_1010_0932, FUN_1040_1faa]
// Callers: [FUN_1078_4f30]

undefined2 __stdcall16far FUN_1068_01a4(int *param_1,int param_2,int *param_3,int *param_4)

{
  int *piVar1;
  undefined2 uVar2;
  int iVar3;
  int *piVar4;
  int *piVar5;
  int *piVar6;
  
  if (*param_4 == 0) {
LAB_1068_01bb:
    uVar2 = 0;
  }
  else {
    if (param_4[1] == param_2) {
      *param_1 = *param_4;
      if (*param_3 == 0) {
        *param_4 = 0;
      }
      else {
        piVar6 = (int *)*(undefined2 *)*param_3;
        piVar5 = piVar6 + 2;
        *param_4 = *param_4 + *piVar5;
        param_4[1] = piVar6[3];
        param_4[2] = piVar6[4];
        iVar3 = piVar6[6];
        param_4[3] = piVar6[5];
        param_4[4] = iVar3;
        piVar1 = piVar6;
        *piVar1 = *piVar1 + -1;
        if (*piVar1 == 0) {
          FUN_1040_1faa(*param_3);
          *param_3 = 0;
        }
        else {
          iVar3 = *piVar6 * 10;
          piVar6 = piVar6 + 7;
LAB_1068_02cd:
          FUN_1010_0932(piVar5,piVar6,iVar3);
        }
      }
    }
    else {
      iVar3 = *param_4;
      piVar6 = (int *)*(undefined2 *)*param_3;
      piVar4 = piVar6 + *piVar6 * 5 + 2;
      for (piVar5 = piVar6 + 2; (piVar4 != piVar5 && (piVar5[1] != param_2)); piVar5 = piVar5 + 5) {
        iVar3 = iVar3 + *piVar5;
      }
      if (piVar4 == piVar5) goto LAB_1068_01bb;
      *param_1 = iVar3 + *piVar5;
      piVar1 = piVar6;
      *piVar1 = *piVar1 + -1;
      if (*piVar1 == 0) {
        FUN_1040_1faa(*param_3);
        *param_3 = 0;
      }
      else if ((int)piVar5 - (int)piVar4 != -10) {
        piVar5[5] = piVar5[5] + *piVar5;
        iVar3 = (((int)piVar4 - (int)piVar5) / 10) * 10 + -10;
        piVar6 = piVar5 + 5;
        goto LAB_1068_02cd;
      }
    }
    uVar2 = 1;
  }
  return uVar2;
}


