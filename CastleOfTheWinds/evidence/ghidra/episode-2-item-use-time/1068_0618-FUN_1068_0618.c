// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:0618; signature and types are provisional.
// Calls: [FUN_1040_1faa, FUN_1010_0932, KERNEL::LOCALLOCK, FUN_1068_070a, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1040_0bb6]

void __stdcall16far FUN_1068_0618(int param_1,int *param_2)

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
    uVar5 = 0x32f0;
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
            FUN_1068_070a(0,0,piVar4[3],piVar4[4],piVar4[2],piVar4[1]);
            piVar1 = piVar4;
            *piVar1 = *piVar1 + -1;
            if (*piVar1 == 0) {
              piVar1 = piVar3;
              *piVar1 = *piVar1 + -1;
              if (*piVar1 == 0) {
                LOCALUNLOCK(uVar5,*param_2,iVar6);
                FUN_1040_1faa(*param_2);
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


