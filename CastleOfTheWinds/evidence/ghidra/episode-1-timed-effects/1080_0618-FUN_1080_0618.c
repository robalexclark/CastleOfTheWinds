// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:0618; signature and types are provisional.
// Calls: [FUN_1080_070a, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1058_1fac, FUN_1010_0932]
// Callers: [FUN_1058_0bb0]

void __stdcall16far FUN_1080_0618(int param_1,int *param_2)

{
  int *piVar1;
  int iVar2;
  int *piVar3;
  int *piVar4;
  undefined2 uVar5;
  int iVar6;
  int *local_8;
  
  if (*param_2 != 0) {
    iVar6 = *param_2;
    uVar5 = 0x2cf0;
    piVar3 = (int *)LOCALLOCK();
    if (piVar3 != (int *)0x0) {
      local_8 = piVar3 + *piVar3 * 5 + 2;
      while( true ) {
        piVar4 = piVar3 + 2;
        iVar2 = param_1 + -1;
        if (param_1 < 1) break;
        param_1 = iVar2;
        if (piVar4 < local_8) {
          do {
            FUN_1080_070a(0,0,piVar4[3],piVar4[4],piVar4[2],piVar4[1]);
            piVar1 = piVar4;
            *piVar1 = *piVar1 + -1;
            if (*piVar1 == 0) {
              piVar1 = piVar3;
              *piVar1 = *piVar1 + -1;
              if (*piVar1 == 0) {
                LOCALUNLOCK(uVar5,*param_2,iVar6);
                FUN_1058_1fac(*param_2);
                *param_2 = 0;
                return;
              }
              if ((int)piVar4 - (int)local_8 != -10) {
                uVar5 = 0x1010;
                FUN_1010_0932(piVar4,piVar4 + 5,(((int)local_8 - (int)piVar4) / 10) * 10 + -10);
              }
              local_8 = local_8 + -5;
            }
            else {
              piVar4 = piVar4 + 5;
            }
          } while (piVar4 < local_8);
        }
      }
      LOCALUNLOCK(uVar5,*param_2,iVar6);
    }
  }
  return;
}


