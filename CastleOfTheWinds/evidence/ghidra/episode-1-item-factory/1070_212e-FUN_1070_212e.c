// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:212e; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1058_0314, KERNEL::LOCALLOCK, FUN_1068_0b7c, FUN_1010_0b0a]
// Callers: [FUN_1068_07c2]

undefined2 __stdcall16far
FUN_1070_212e(uint param_1,undefined2 param_2,uint param_3,undefined2 param_4)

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
  
  uVar10 = 0x2cf0;
  uVar12 = param_4;
  puVar3 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1070_21a8;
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
    uVar10 = 0x1070;
    if (uVar2 == 0) break;
LAB_1070_21a8:
    param_3 = FUN_1070_2a26(param_1,0x14,0x180,uVar10,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar3 = 3;
  puVar3[1] = (undefined1)param_3;
  *(uint *)(puVar3 + 8) = *(uint *)(puVar3 + 8) & 0xff7f | 0x40;
  iVar9 = param_3 * 0xe;
  uVar10 = *(undefined2 *)(iVar9 + 0x22d7);
  *(undefined2 *)(puVar3 + 2) = *(undefined2 *)(iVar9 + 0x22d5);
  *(undefined2 *)(puVar3 + 4) = uVar10;
  if (*(int *)(iVar9 + 0x22d1) == 0) {
    LOCALUNLOCK(0x1070,param_4,uVar12);
  }
  else {
    iVar4 = FUN_1058_0314(param_2);
    iVar5 = FUN_1058_0314(param_2);
    iVar6 = FUN_1058_0314(param_2);
    iVar7 = FUN_1058_0314(param_2);
    uVar8 = (iVar7 + iVar6 + iVar5 + iVar4 + 0x32U) / *(uint *)(iVar9 + 0x22dd);
    puVar3[8] = puVar3[8] | 0x20;
    uVar11 = FUN_1010_0b0a(*(undefined2 *)(iVar9 + 0x22d9),*(undefined2 *)(iVar9 + 0x22db),uVar8,0);
    puVar1 = (uint *)(puVar3 + 2);
    uVar2 = *puVar1;
    *puVar1 = *puVar1 + (uint)uVar11;
    *(uint *)(puVar3 + 4) =
         *(int *)(puVar3 + 4) + (int)((ulong)uVar11 >> 0x10) + (uint)CARRY2(uVar2,(uint)uVar11);
    *(uint *)(puVar3 + 8) = *(uint *)(puVar3 + 8) & 0xfbff | 0x200;
    LOCALUNLOCK(0x1010,param_4);
    iVar4 = FUN_1068_0b7c(uVar8,0,0,0,0,0,param_4);
    if (iVar4 != 0) {
      if (param_3 == 7) {
        iVar4 = -1;
      }
      else {
        iVar4 = 0;
      }
      iVar9 = FUN_1068_0b7c(0,iVar4,iVar4 >> 0xf,*(undefined2 *)(iVar9 + 0x22d3),
                            *(int *)(iVar9 + 0x22d1),4,param_4);
      if (iVar9 != 0) {
        return param_4;
      }
    }
    param_4 = 0;
  }
  return param_4;
}


