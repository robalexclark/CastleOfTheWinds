// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:2560; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, FUN_1040_031a, KERNEL::LOCALLOCK, FUN_1010_0b0a, FUN_1010_0bb8]
// Callers: [FUN_1058_0eda, FUN_1058_10e4, FUN_1058_07ea, FUN_1058_02ac, FUN_1058_0900, FUN_1058_1838, FUN_1058_1c70]

int __stdcall16far FUN_1058_2560(byte param_1,uint param_2,uint param_3,undefined2 param_4)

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
  
  uVar8 = 0x32f0;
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
    uVar8 = 0x1040;
    iVar7 = FUN_1040_031a(iVar4 * 2 + 1);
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
    if (iVar7 < 1) goto LAB_1058_2642;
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
LAB_1058_2642:
  LOCALUNLOCK(uVar8,param_4,uVar10);
  return iVar7;
}


