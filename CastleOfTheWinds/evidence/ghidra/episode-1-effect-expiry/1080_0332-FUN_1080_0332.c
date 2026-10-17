// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:0332; signature and types are provisional.
// Calls: [FUN_1080_070a, FUN_1058_1fac, FUN_1010_0932]
// Callers: [FUN_1080_02e4]

void __stdcall16far FUN_1080_0332(int *param_1,int *param_2)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  
  iVar2 = *param_2;
  while ((iVar2 == 0 &&
         (FUN_1080_070a(1,0,param_2[3],param_2[4],param_2[2],param_2[1]), *param_1 != 0))) {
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
      FUN_1058_1fac(*param_1);
      *param_1 = 0;
    }
    else {
      FUN_1010_0932(piVar3 + 2,piVar3 + 7,*piVar3 * 10);
    }
    iVar2 = *param_2;
  }
  return;
}


