// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:1df0; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1050_0b7a, FUN_1058_29f8, FUN_1040_031a, KERNEL::LOCALUNLOCK, FUN_1010_0b0a]
// Callers: [FUN_1050_07c0]

undefined2 __stdcall16far FUN_1058_1df0(uint param_1,uint param_2,uint param_3,undefined2 param_4)

{
  uint *puVar1;
  uint uVar2;
  undefined2 uVar3;
  undefined1 *puVar4;
  int iVar5;
  int iVar6;
  uint uVar7;
  int iVar8;
  undefined4 uVar9;
  undefined2 uVar10;
  
  uVar10 = param_4;
  puVar4 = (undefined1 *)LOCALLOCK();
  if (param_3 != 0) goto LAB_1058_1e1d;
  if ((param_1 & 0x40) != 0) goto LAB_1058_1e1d;
  while( true ) {
    param_3 = FUN_1058_29f8(param_1,7,0x2a5,0x32f0,param_2);
    param_3 = param_3 & 0xff;
LAB_1058_1e1d:
    if ((param_1 & 1) != 0) break;
    if ((param_1 & 8) != 0) {
      param_3 = 3;
      goto LAB_1058_1e28;
    }
    if (((param_1 & 6) == 0) || (param_3 != 3)) goto LAB_1058_1e28;
  }
  param_3 = 0;
LAB_1058_1e28:
  *puVar4 = 4;
  puVar4[1] = (char)param_3;
  *(uint *)(puVar4 + 8) = *(uint *)(puVar4 + 8) & 0xff7f | 0x40;
  iVar8 = param_3 * 0xe;
  uVar3 = *(undefined2 *)(iVar8 + 0x1f4f);
  *(undefined2 *)(puVar4 + 2) = *(undefined2 *)(iVar8 + 0x1f4d);
  *(undefined2 *)(puVar4 + 4) = uVar3;
  if (*(int *)(iVar8 + 0x1f49) == 0) {
    LOCALUNLOCK(0x1058,param_4,uVar10);
  }
  else {
    iVar5 = FUN_1040_031a(param_2 >> 1);
    iVar6 = FUN_1040_031a(param_2 >> 1);
    uVar7 = (iVar6 + iVar5 + 0x14U) / *(uint *)(iVar8 + 0x1f55);
    puVar4[8] = puVar4[8] | 0x20;
    uVar9 = FUN_1010_0b0a(*(undefined2 *)(iVar8 + 0x1f51),*(undefined2 *)(iVar8 + 0x1f53),uVar7,0);
    puVar1 = (uint *)(puVar4 + 2);
    uVar2 = *puVar1;
    *puVar1 = *puVar1 + (uint)uVar9;
    *(uint *)(puVar4 + 4) =
         *(int *)(puVar4 + 4) + (int)((ulong)uVar9 >> 0x10) + (uint)CARRY2(uVar2,(uint)uVar9);
    *(uint *)(puVar4 + 8) = *(uint *)(puVar4 + 8) & 0xfbff | 0x200;
    LOCALUNLOCK(0x1010,param_4);
    iVar5 = FUN_1050_0b7a(uVar7,0,0,0,0,0,param_4);
    if ((iVar5 == 0) ||
       (iVar8 = FUN_1050_0b7a(0,0,0,*(undefined2 *)(iVar8 + 0x1f4b),*(int *)(iVar8 + 0x1f49),4,
                              param_4), iVar8 == 0)) {
      param_4 = 0;
    }
  }
  return param_4;
}


