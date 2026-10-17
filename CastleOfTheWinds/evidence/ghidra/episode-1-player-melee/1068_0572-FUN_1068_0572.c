// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:0572; signature and types are provisional.
// Calls: [FUN_1068_0162, FUN_1058_1fac, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1090_0f48, FUN_1040_15e4]

bool __stdcall16far FUN_1068_0572(undefined2 param_1,undefined2 param_2)

{
  int iVar1;
  bool bVar2;
  int iVar3;
  int iVar4;
  int iVar5;
  int *piVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  
  uVar7 = 0x2cf0;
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
      if ((*piVar6 != 0) && (iVar4 = FUN_1068_0162(1,0xffff,param_1,*piVar6), iVar4 == 0)) {
        bVar2 = true;
        break;
      }
      piVar6 = (int *)((int)piVar6 + 5);
      iVar5 = iVar5 + 1;
    } while (iVar5 < iVar1);
  }
  if ((!bVar2) && (*(int *)(iVar3 + 6) != 0)) {
    uVar7 = 0x1058;
    FUN_1058_1fac(*(undefined2 *)(iVar3 + 6));
  }
  LOCALUNLOCK(uVar7,param_2,uVar8);
  if (!bVar2) {
    FUN_1058_1fac(param_2);
  }
  return !bVar2;
}


