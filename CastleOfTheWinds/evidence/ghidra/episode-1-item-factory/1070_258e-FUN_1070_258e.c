// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:258e; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1058_0314, KERNEL::LOCALLOCK, FUN_1010_0bb8, FUN_1010_0b0a]
// Callers: [FUN_1070_10e4, FUN_1070_0eda, FUN_1070_07ea, FUN_1070_1804, FUN_1070_1c3c, FUN_1070_02ac, FUN_1070_0900]

int __stdcall16far FUN_1070_258e(byte param_1,uint param_2,uint param_3,undefined2 param_4)

{
  uint *puVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  int iVar6;
  int iVar7;
  undefined2 uVar8;
  undefined4 uVar9;
  undefined2 uVar10;
  
  uVar8 = 0x2cf0;
  uVar10 = param_4;
  iVar3 = LOCALLOCK();
  iVar7 = 0;
  if ((param_1 & 1) == 0) {
    if (param_3 < param_2) {
      if (param_3 < param_2 >> 1) {
        iVar4 = 1;
      }
      else {
        iVar4 = 2;
      }
    }
    else {
      iVar4 = 3;
    }
    uVar8 = 0x1058;
    iVar7 = FUN_1058_0314(iVar4 * 2 + 1);
    iVar7 = iVar7 - iVar4;
    if (iVar7 == 0) {
      iVar7 = 1;
    }
    if (((param_1 & 6) != 0) && (iVar7 < 0)) {
      iVar7 = -iVar7;
    }
    if (((param_1 & 8) != 0) && (0 < iVar7)) {
      iVar7 = -iVar7;
    }
  }
  if (iVar7 < 0) {
    *(undefined2 *)(iVar3 + 4) = 0;
    *(undefined2 *)(iVar3 + 2) = 0;
    uVar5 = *(uint *)(iVar3 + 8) & 0xfdff | 0x400;
  }
  else {
    if (iVar7 < 1) goto LAB_1070_2670;
    uVar9 = FUN_1010_0bb8(*(undefined2 *)(iVar3 + 2),*(undefined2 *)(iVar3 + 4),10,0);
    iVar4 = (int)((ulong)uVar9 >> 0x10);
    uVar5 = (uint)uVar9;
    if ((iVar4 == 0) && (uVar5 < 500)) {
      uVar5 = 500;
    }
    for (iVar6 = iVar7 << 1; iVar6 != 0; iVar6 = iVar6 + -1) {
      uVar9 = FUN_1010_0b0a(iVar6,iVar6 >> 0xf,uVar5,iVar4);
      puVar1 = (uint *)(iVar3 + 2);
      uVar2 = *puVar1;
      *puVar1 = *puVar1 + (uint)uVar9;
      *(int *)(iVar3 + 4) =
           *(int *)(iVar3 + 4) + (int)((ulong)uVar9 >> 0x10) + (uint)CARRY2(uVar2,(uint)uVar9);
    }
    uVar8 = 0x1010;
    uVar5 = *(uint *)(iVar3 + 8) & 0xfbff | 0x200;
  }
  *(uint *)(iVar3 + 8) = uVar5;
LAB_1070_2670:
  LOCALUNLOCK(uVar8,param_4,uVar10);
  return iVar7;
}


