// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:1972; signature and types are provisional.
// Calls: [FUN_1050_0b7a, FUN_1058_29f8, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1040_031a]
// Callers: [FUN_1050_07c0]

int * __stdcall16far FUN_1058_1972(uint param_1,uint param_2,uint param_3,int *param_4)

{
  undefined2 uVar1;
  undefined1 *puVar2;
  int iVar3;
  int *piVar4;
  uint uVar5;
  byte *pbVar6;
  int iVar7;
  undefined2 uVar8;
  int local_8;
  
  piVar4 = param_4;
  puVar2 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1058_19c9;
  while( true ) {
    if ((param_1 & 1) != 0) {
      param_3 = 0;
    }
    iVar3 = param_3 * 10;
    if ((*(int *)(iVar3 + 0x1af2) != 0 || *(int *)(iVar3 + 0x1af0) != 0) || ((param_1 & 6) == 0))
    break;
LAB_1058_19c9:
    iVar3 = FUN_1040_031a(5);
    if (iVar3 == 0) {
      param_3 = 1;
    }
    else {
      param_3 = FUN_1058_29f8(param_1,0x27,0x1c8,0x1040,param_2);
      param_3 = param_3 & 0xff;
    }
  }
  *puVar2 = 2;
  puVar2[1] = (char)param_3;
  puVar2[8] = puVar2[8] | 0x10;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xff7f | 0x40;
  if (param_3 == 1) {
    pbVar6 = (byte *)&DAT_10d8_055a;
    iVar7 = 0;
    do {
      if ((param_2 >> 1) + 1 < (uint)*pbVar6) break;
      iVar7 = iVar7 + 1;
      pbVar6 = pbVar6 + 0xc;
    } while (pbVar6 < (byte *)0x6da);
    do {
      uVar8 = 0x1040;
      local_8 = FUN_1040_031a(iVar7);
    } while (*(char *)(local_8 * 0xc + 0x55c) == -2);
    uVar5 = (uint)*(byte *)(local_8 * 0xc + 0x55a);
    *(uint *)(puVar2 + 2) = uVar5 * uVar5 * 400;
    *(undefined2 *)(puVar2 + 4) = 0;
  }
  else {
    local_8 = *(int *)(iVar3 + 0x1aec);
    uVar8 = 0x1058;
    uVar1 = *(undefined2 *)(iVar3 + 0x1af2);
    *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar3 + 0x1af0);
    *(undefined2 *)(puVar2 + 4) = uVar1;
  }
  LOCALUNLOCK(uVar8,param_4,piVar4);
  piVar4 = param_4;
  if (*(int *)(iVar3 + 0x1aea) != 0) {
    iVar3 = FUN_1050_0b7a(0,*(undefined2 *)(iVar3 + 0x1aee),0,local_8,*(int *)(iVar3 + 0x1aea),4,
                          param_4);
    piVar4 = (int *)0x0;
    if (iVar3 != 0) {
      *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
      piVar4 = param_4;
    }
  }
  return piVar4;
}


