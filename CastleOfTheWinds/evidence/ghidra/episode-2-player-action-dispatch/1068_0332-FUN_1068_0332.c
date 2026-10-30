// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:0332; signature and types are provisional.
// Calls: [FUN_1068_070a, FUN_1010_0932, FUN_1040_1faa]
// Callers: [FUN_1068_02e4]

void __stdcall16far FUN_1068_0332(int *param_1,int *param_2)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  
  iVar2 = *param_2;
  while ((iVar2 == 0 &&
         (FUN_1068_070a(1,0,param_2[3],param_2[4],param_2[2],param_2[1]), *param_1 != 0))) {
    piVar3 = (int *)*(undefined2 *)*param_1;
    *param_2 = piVar3[2];
    param_2[1] = piVar3[3];
    param_2[2] = piVar3[4];
    iVar2 = piVar3[6];
    param_2[3] = piVar3[5];
    param_2[4] = iVar2;
    piVar1 = piVar3;
    *piVar1 = *piVar1 + -1;
    if (*piVar1 == 0) {
      FUN_1040_1faa(*param_1);
      *param_1 = 0;
    }
    else {
      FUN_1010_0932(piVar3 + 2,piVar3 + 7,*piVar3 * 10);
    }
    iVar2 = *param_2;
  }
  return;
}


