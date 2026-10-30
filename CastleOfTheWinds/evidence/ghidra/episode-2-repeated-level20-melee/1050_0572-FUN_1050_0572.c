// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:0572; signature and types are provisional.
// Calls: [FUN_1050_0162, KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1040_1faa]
// Callers: [FUN_1028_1608, FUN_1078_200e]

bool __stdcall16far FUN_1050_0572(undefined2 param_1,undefined2 param_2)

{
  int iVar1;
  bool bVar2;
  int iVar3;
  int iVar4;
  int iVar5;
  int *piVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  
  uVar7 = 0x32f0;
  uVar8 = param_2;
  iVar3 = LOCALLOCK();
  iVar1 = *(int *)(iVar3 + 0x24);
  bVar2 = false;
  if (iVar1 < 1) {
    bVar2 = false;
  }
  else {
    piVar6 = (int *)(iVar3 + 0x2b);
    iVar5 = 0;
    do {
      if ((*piVar6 != 0) && (iVar4 = FUN_1050_0162(1,0xffff,param_1,*piVar6), iVar4 == 0)) {
        bVar2 = true;
        break;
      }
      piVar6 = (int *)((int)piVar6 + 5);
      iVar5 = iVar5 + 1;
    } while (iVar5 < iVar1);
  }
  if ((!bVar2) && (*(int *)(iVar3 + 6) != 0)) {
    uVar7 = 0x1040;
    FUN_1040_1faa(*(undefined2 *)(iVar3 + 6));
  }
  LOCALUNLOCK(uVar7,param_2,uVar8);
  if (!bVar2) {
    FUN_1040_1faa(param_2);
  }
  return !bVar2;
}


