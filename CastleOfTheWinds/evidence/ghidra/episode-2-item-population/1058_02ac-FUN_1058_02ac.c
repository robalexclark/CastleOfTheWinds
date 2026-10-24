// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:02ac; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1040_031a, FUN_1058_2560, FUN_1050_0b7a, FUN_1058_29f8]
// Callers: [FUN_1050_07c0]

int * __stdcall16far FUN_1058_02ac(uint param_1,int param_2,uint param_3,int *param_4)

{
  uint *puVar1;
  int *piVar2;
  undefined1 *puVar3;
  int iVar4;
  int iVar5;
  uint uVar6;
  undefined2 uVar7;
  uint uVar8;
  undefined2 uVar9;
  int *piVar10;
  
  piVar10 = param_4;
  puVar3 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1058_29f8(param_1,0xb,0x29a,0x32f0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar3 = 7;
  puVar3[1] = (undefined1)param_3;
  *(uint *)(puVar3 + 8) = *(uint *)(puVar3 + 8) & 0xffbf | 0x80;
  iVar5 = param_3 * 6;
  uVar9 = 0x1058;
  uVar7 = *(undefined2 *)(iVar5 + 0x428);
  *(undefined2 *)(puVar3 + 2) = *(undefined2 *)(iVar5 + 0x426);
  *(undefined2 *)(puVar3 + 4) = uVar7;
  if (param_3 == 0) {
    puVar3[9] = puVar3[9] | 1;
  }
  else if ((param_1 & 1) == 0) {
    if ((param_1 & 0xc) == 0) {
      iVar4 = 0;
      uVar9 = 0x1040;
      uVar6 = FUN_1040_031a(100);
      uVar8 = (param_2 + 10) * 2;
      if (uVar8 < uVar6 || uVar8 - uVar6 == 0) goto LAB_1058_0367;
    }
    iVar4 = FUN_1058_2560(param_1,0xf,param_2,param_4);
    goto LAB_1058_0367;
  }
  iVar4 = 0;
LAB_1058_0367:
  LOCALUNLOCK(uVar9,param_4,piVar10);
  iVar5 = FUN_1050_0b7a(0,0,0,*(undefined2 *)(iVar5 + 0x424),0x38,3,param_4);
  if ((iVar5 == 0) ||
     ((iVar4 != 0 && (iVar5 = FUN_1050_0b7a(0,0,0,iVar4 * 5,3,3,param_4), iVar5 == 0)))) {
    param_4 = (int *)0x0;
  }
  else if ((iVar4 != 0) &&
          (((param_1 & 0x10) != 0 || (uVar6 = FUN_1040_031a(100), uVar6 < (uint)(param_2 * 3))))) {
    uVar9 = 3;
    piVar10 = param_4;
    iVar5 = FUN_1040_031a(5);
    if (iVar4 < 1) {
      uVar7 = 0xffff;
    }
    else {
      uVar7 = 1;
    }
    FUN_1050_0b7a(0,0,0,uVar7,*(undefined2 *)(iVar5 * 2 + 0x466),uVar9,piVar10);
    if (0 < iVar4) {
      iVar5 = *param_4;
      puVar1 = (uint *)(iVar5 + 2);
      uVar6 = *puVar1;
      *puVar1 = (uint)((undefined1 *)&DAT_10d8_4e20 + *puVar1);
      piVar2 = (int *)(iVar5 + 4);
      *piVar2 = *piVar2 + (uint)(0xb1df < uVar6);
    }
  }
  return param_4;
}


