// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:0470; signature and types are provisional.
// Calls: [FUN_1068_07c2, FUN_1068_0066, FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1068_0162, FUN_1058_0314, KERNEL::LOCALREALLOC, KERNEL::LOCALLOCK]
// Callers: [FUN_1068_07c2]

int * __stdcall16far FUN_1070_0470(uint param_1,undefined2 param_2,uint param_3,undefined2 param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  int *piVar3;
  uint uVar4;
  int iVar5;
  int iVar6;
  uint *puVar7;
  undefined2 uVar8;
  
  uVar8 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) {
    param_3 = FUN_1070_2a26(param_1,6,0x194,0x2cf0,param_2);
    param_3 = param_3 & 0xff;
  }
  *puVar2 = 0xf;
  puVar2[1] = (undefined1)param_3;
  puVar2[9] = puVar2[9] | 0x41;
  iVar5 = param_3 * 0xe;
  uVar1 = *(undefined2 *)(iVar5 + 0x639);
  *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar5 + 0x637);
  *(undefined2 *)(puVar2 + 4) = uVar1;
  *(undefined2 *)(puVar2 + 0xc) = 300;
  *(undefined2 *)(puVar2 + 0xe) = 0;
  *(undefined2 *)(puVar2 + 0x10) = 300;
  *(undefined2 *)(puVar2 + 0x12) = 0;
  uVar1 = *(undefined2 *)(iVar5 + 0x63d);
  *(undefined2 *)(puVar2 + 0x14) = *(undefined2 *)(iVar5 + 0x63b);
  *(undefined2 *)(puVar2 + 0x16) = uVar1;
  uVar1 = *(undefined2 *)(iVar5 + 0x641);
  *(undefined2 *)(puVar2 + 0x18) = *(undefined2 *)(iVar5 + 0x63f);
  *(undefined2 *)(puVar2 + 0x1a) = uVar1;
  LOCALUNLOCK(0x1070,param_4,uVar8);
  piVar3 = (int *)LOCALREALLOC(0x1070,0x42,(*(int *)(iVar5 + 0x635) + 8) * 5);
  if (piVar3 != (int *)0x0) {
    iVar6 = *piVar3;
    *(int *)(*piVar3 + 0x26) = *(int *)(iVar5 + 0x635);
    *(undefined2 *)(iVar6 + 0x24) = *(undefined2 *)(iVar6 + 0x26);
    if (*(char *)(iVar6 + 1) == '\x04') {
      for (puVar7 = (uint *)(iVar6 + 0x32); puVar7 < (uint *)(iVar6 + 0x5aU); puVar7 = puVar7 + 5) {
        *puVar7 = *puVar7 & 0xff81 | 1;
        *(uint *)((int)puVar7 + 5) = *(uint *)((int)puVar7 + 5) & 0xff82 | 2;
      }
    }
    else if (*(char *)(iVar6 + 1) == '\x05') {
      for (puVar7 = (uint *)(iVar6 + 0x32); puVar7 < (uint *)(iVar6 + 0x46U);
          puVar7 = (uint *)((int)puVar7 + 5)) {
        *puVar7 = *puVar7 & 0xff83 | 3;
      }
    }
  }
  if (((param_3 != 0) && ((param_1 & 0x20) != 0)) &&
     (((((param_1 & 0x80) != 0 || (uVar4 = FUN_1058_0314(100), uVar4 < 0x22)) &&
       ((iVar5 = FUN_1068_07c2(param_1,0,1,param_2), iVar5 != 0 &&
        (iVar6 = FUN_1068_0162(0,0,piVar3,iVar5), iVar6 == 0)))) ||
      ((((param_1 & 0x80) != 0 || (uVar4 = FUN_1058_0314(100), uVar4 < 0x22)) &&
       ((iVar5 = FUN_1068_07c2(param_1,0,2,param_2), iVar5 != 0 &&
        (iVar6 = FUN_1068_0162(0,1,piVar3,iVar5), iVar6 == 0)))))))) {
    FUN_1068_0066(iVar5);
  }
  return piVar3;
}


