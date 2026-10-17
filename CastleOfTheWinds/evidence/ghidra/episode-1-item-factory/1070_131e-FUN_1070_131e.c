// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:131e; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

int * __stdcall16far FUN_1070_131e(uint param_1,undefined2 param_2,uint param_3,int *param_4)

{
  undefined1 *puVar1;
  int iVar2;
  int iVar3;
  int *piVar4;
  undefined2 uVar5;
  int *piVar6;
  
  uVar5 = 0x2cf0;
  piVar6 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  puVar1[8] = puVar1[8] | 0x10;
  *(uint *)(puVar1 + 8) = *(uint *)(puVar1 + 8) & 0xff7f | 0x40;
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1070_1393;
  while( true ) {
    if ((param_1 & 1) != 0) {
      param_3 = 0;
    }
    iVar3 = param_3 * 0x14;
    piVar4 = (int *)(iVar3 + 0x14a8);
    uVar5 = 0x1070;
    if (((*(int *)(iVar3 + 0x14ba) != 0 || *(int *)(iVar3 + 0x14b8) != 0) || ((param_1 & 6) == 0))
       && ((uVar5 = 0x1070, *(int *)(iVar3 + 0x14ba) == 0 && *(int *)(iVar3 + 0x14b8) == 0 ||
           ((param_1 & 8) == 0)))) break;
LAB_1070_1393:
    param_3 = FUN_1070_2a26(param_1,0x2b,0x19d,uVar5,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar1 = 1;
  puVar1[1] = (undefined1)param_3;
  uVar5 = *(undefined2 *)(iVar3 + 0x14ba);
  *(undefined2 *)(puVar1 + 2) = *(undefined2 *)(iVar3 + 0x14b8);
  *(undefined2 *)(puVar1 + 4) = uVar5;
  LOCALUNLOCK(0x1070,param_4,piVar6);
  if (*piVar4 != 0) {
    if ((*(int *)(iVar3 + 0x14ae) != 0) &&
       (iVar2 = FUN_1068_0b7c(0x1e,*(undefined2 *)(iVar3 + 0x14ac),0,-*(int *)(iVar3 + 0x14aa),
                              *piVar4,0xc,param_4), iVar2 == 0)) {
      return (int *)0x0;
    }
    iVar2 = FUN_1068_0b7c(0,*(undefined2 *)(iVar3 + 0x14ac),0,*(undefined2 *)(iVar3 + 0x14aa),
                          *piVar4,4,param_4);
    if (iVar2 == 0) {
      return (int *)0x0;
    }
    *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
  }
  if (*(int *)(iVar3 + 0x14b0) == 0) {
    return param_4;
  }
  if (((*(int *)(iVar3 + 0x14b6) == 0) ||
      (iVar2 = FUN_1068_0b7c(0x1e,*(undefined2 *)(iVar3 + 0x14b4),0,-*(int *)(iVar3 + 0x14b2),
                             *(undefined2 *)(iVar3 + 0x14b0),0xc,param_4), iVar2 != 0)) &&
     (iVar3 = FUN_1068_0b7c(0,*(undefined2 *)(iVar3 + 0x14b4),0,*(undefined2 *)(iVar3 + 0x14b2),
                            *(undefined2 *)(iVar3 + 0x14b0),4,param_4), iVar3 != 0)) {
    *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
    return param_4;
  }
  return (int *)0x0;
}


