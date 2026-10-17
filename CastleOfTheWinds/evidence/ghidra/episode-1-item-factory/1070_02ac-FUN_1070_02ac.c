// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:02ac; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1058_0314, FUN_1070_258e, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

int * __stdcall16far FUN_1070_02ac(uint param_1,int param_2,uint param_3,int *param_4)

{
  uint *puVar1;
  int *piVar2;
  undefined1 *puVar3;
  int iVar4;
  int iVar5;
  uint uVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  int *piVar9;
  
  piVar9 = param_4;
  puVar3 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1070_2a26(param_1,0xb,0x29a,0x2cf0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar3 = 7;
  puVar3[1] = (undefined1)param_3;
  *(uint *)(puVar3 + 8) = *(uint *)(puVar3 + 8) & 0xffbf | 0x80;
  iVar5 = param_3 * 6;
  uVar8 = 0x1070;
  uVar7 = *(undefined2 *)(iVar5 + 0x428);
  *(undefined2 *)(puVar3 + 2) = *(undefined2 *)(iVar5 + 0x426);
  *(undefined2 *)(puVar3 + 4) = uVar7;
  if (param_3 == 0) {
    puVar3[9] = puVar3[9] | 1;
  }
  else if ((param_1 & 1) == 0) {
    if ((param_1 & 0xc) == 0) {
      iVar4 = 0;
      uVar8 = 0x1058;
      uVar6 = FUN_1058_0314(100);
      if ((uint)((param_2 + 10) * 2) <= uVar6) goto LAB_1070_0367;
    }
    iVar4 = FUN_1070_258e(param_1,0xf,param_2,param_4);
    goto LAB_1070_0367;
  }
  iVar4 = 0;
LAB_1070_0367:
  LOCALUNLOCK(uVar8,param_4,piVar9);
  iVar5 = FUN_1068_0b7c(0,0,0,*(undefined2 *)(iVar5 + 0x424),0x38,3,param_4);
  if ((iVar5 == 0) ||
     ((iVar4 != 0 && (iVar5 = FUN_1068_0b7c(0,0,0,iVar4 * 5,3,3,param_4), iVar5 == 0)))) {
    param_4 = (int *)0x0;
  }
  else if ((iVar4 != 0) &&
          (((param_1 & 0x10) != 0 || (uVar6 = FUN_1058_0314(100), uVar6 < (uint)(param_2 * 3))))) {
    uVar8 = 3;
    piVar9 = param_4;
    iVar5 = FUN_1058_0314(5);
    if (iVar4 < 1) {
      uVar7 = 0xffff;
    }
    else {
      uVar7 = 1;
    }
    FUN_1068_0b7c(0,0,0,uVar7,*(undefined2 *)(iVar5 * 2 + 0x466),uVar8,piVar9);
    if (0 < iVar4) {
      iVar5 = *param_4;
      puVar1 = (uint *)(iVar5 + 2);
      uVar6 = *puVar1;
      *puVar1 = (int)(undefined2 *)&DAT_10f8_4e20 + *puVar1;
      piVar2 = (int *)(iVar5 + 4);
      *piVar2 = *piVar2 + (uint)(0xb1df < uVar6);
    }
  }
  return param_4;
}


