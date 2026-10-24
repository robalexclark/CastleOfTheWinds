// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:2100; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1050_0b7a, FUN_1058_29f8, FUN_1040_031a, KERNEL::LOCALUNLOCK, FUN_1010_0b0a]
// Callers: [FUN_1050_07c0]

undefined2 __stdcall16far
FUN_1058_2100(uint param_1,undefined2 param_2,uint param_3,undefined2 param_4)

{
  uint *puVar1;
  uint uVar2;
  undefined1 *puVar3;
  int iVar4;
  int iVar5;
  int iVar6;
  int iVar7;
  uint uVar8;
  int iVar9;
  undefined2 uVar10;
  undefined4 uVar11;
  undefined2 uVar12;
  
  uVar10 = 0x32f0;
  uVar12 = param_4;
  puVar3 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1058_217a;
  while( true ) {
    if ((param_1 & 1) != 0) {
      param_3 = 0;
    }
    if ((param_1 & 0xe) == 0) break;
    switch(param_3) {
    case 0:
    case 6:
    case 7:
    case 0xc:
    case 0xf:
      uVar2 = param_1 & 6;
      break;
    default:
      uVar2 = param_1 & 8;
    }
    uVar10 = 0x1058;
    if (uVar2 == 0) break;
LAB_1058_217a:
    param_3 = FUN_1058_29f8(param_1,0x14,0x180,uVar10,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar3 = 3;
  puVar3[1] = (undefined1)param_3;
  *(uint *)(puVar3 + 8) = *(uint *)(puVar3 + 8) & 0xff7f | 0x40;
  iVar9 = param_3 * 0xe;
  uVar10 = *(undefined2 *)(iVar9 + 0x22a9);
  *(undefined2 *)(puVar3 + 2) = *(undefined2 *)(iVar9 + 0x22a7);
  *(undefined2 *)(puVar3 + 4) = uVar10;
  if (*(int *)(iVar9 + 0x22a3) == 0) {
    LOCALUNLOCK(0x1058,param_4,uVar12);
  }
  else {
    iVar4 = FUN_1040_031a(param_2);
    iVar5 = FUN_1040_031a(param_2);
    iVar6 = FUN_1040_031a(param_2);
    iVar7 = FUN_1040_031a(param_2);
    uVar8 = (iVar7 + iVar6 + iVar5 + iVar4 + 0x32U) / *(uint *)(iVar9 + 0x22af);
    puVar3[8] = puVar3[8] | 0x20;
    uVar11 = FUN_1010_0b0a(*(undefined2 *)(iVar9 + 0x22ab),*(undefined2 *)(iVar9 + 0x22ad),uVar8,0);
    puVar1 = (uint *)(puVar3 + 2);
    uVar2 = *puVar1;
    *puVar1 = *puVar1 + (uint)uVar11;
    *(uint *)(puVar3 + 4) =
         *(int *)(puVar3 + 4) + (int)((ulong)uVar11 >> 0x10) + (uint)CARRY2(uVar2,(uint)uVar11);
    *(uint *)(puVar3 + 8) = *(uint *)(puVar3 + 8) & 0xfbff | 0x200;
    LOCALUNLOCK(0x1010,param_4);
    iVar4 = FUN_1050_0b7a(uVar8,0,0,0,0,0,param_4);
    if (iVar4 != 0) {
      if (param_3 == 7) {
        iVar4 = -1;
      }
      else {
        iVar4 = 0;
      }
      iVar9 = FUN_1050_0b7a(0,iVar4,iVar4 >> 0xf,*(undefined2 *)(iVar9 + 0x22a5),
                            *(int *)(iVar9 + 0x22a3),4,param_4);
      if (iVar9 != 0) {
        return param_4;
      }
    }
    param_4 = 0;
  }
  return param_4;
}


