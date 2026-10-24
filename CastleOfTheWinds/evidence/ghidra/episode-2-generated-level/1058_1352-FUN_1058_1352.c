// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:1352; signature and types are provisional.
// Calls: [FUN_1050_0b7a, FUN_1058_29f8, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1050_07c0]

int * __stdcall16far FUN_1058_1352(uint param_1,undefined2 param_2,uint param_3,int *param_4)

{
  undefined1 *puVar1;
  int iVar2;
  int iVar3;
  int *piVar4;
  undefined2 uVar5;
  int *piVar6;
  
  uVar5 = 0x32f0;
  piVar6 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  puVar1[8] = puVar1[8] | 0x10;
  *(uint *)(puVar1 + 8) = *(uint *)(puVar1 + 8) & 0xff7f | 0x40;
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1058_13c7;
  while( true ) {
    if ((param_1 & 1) != 0) {
      param_3 = 0;
    }
    iVar3 = param_3 * 0x14;
    piVar4 = (int *)(iVar3 + 0x14dc);
    uVar5 = 0x1058;
    if (((*(int *)(iVar3 + 0x14ee) != 0 || *(int *)(iVar3 + 0x14ec) != 0) || ((param_1 & 6) == 0))
       && ((uVar5 = 0x1058, *(int *)(iVar3 + 0x14ee) == 0 && *(int *)(iVar3 + 0x14ec) == 0 ||
           ((param_1 & 8) == 0)))) break;
LAB_1058_13c7:
    param_3 = FUN_1058_29f8(param_1,0x2b,0x19d,uVar5,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar1 = 1;
  puVar1[1] = (undefined1)param_3;
  uVar5 = *(undefined2 *)(iVar3 + 0x14ee);
  *(undefined2 *)(puVar1 + 2) = *(undefined2 *)(iVar3 + 0x14ec);
  *(undefined2 *)(puVar1 + 4) = uVar5;
  LOCALUNLOCK(0x1058,param_4,piVar6);
  if (*piVar4 != 0) {
    if ((*(int *)(iVar3 + 0x14e2) != 0) &&
       (iVar2 = FUN_1050_0b7a(0x1e,*(undefined2 *)(iVar3 + 0x14e0),0,-*(int *)(iVar3 + 0x14de),
                              *piVar4,0xc,param_4), iVar2 == 0)) {
      return (int *)0x0;
    }
    iVar2 = FUN_1050_0b7a(0,*(undefined2 *)(iVar3 + 0x14e0),0,*(undefined2 *)(iVar3 + 0x14de),
                          *piVar4,4,param_4);
    if (iVar2 == 0) {
      return (int *)0x0;
    }
    *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
  }
  if (*(int *)(iVar3 + 0x14e4) == 0) {
    return param_4;
  }
  if (((*(int *)(iVar3 + 0x14ea) == 0) ||
      (iVar2 = FUN_1050_0b7a(0x1e,*(undefined2 *)(iVar3 + 0x14e8),0,-*(int *)(iVar3 + 0x14e6),
                             *(undefined2 *)(iVar3 + 0x14e4),0xc,param_4), iVar2 != 0)) &&
     (iVar3 = FUN_1050_0b7a(0,*(undefined2 *)(iVar3 + 0x14e8),0,*(undefined2 *)(iVar3 + 0x14e6),
                            *(undefined2 *)(iVar3 + 0x14e4),4,param_4), iVar3 != 0)) {
    *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
    return param_4;
  }
  return (int *)0x0;
}


