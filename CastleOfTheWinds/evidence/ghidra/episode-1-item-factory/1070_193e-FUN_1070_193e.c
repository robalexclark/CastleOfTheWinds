// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:193e; signature and types are provisional.
// Calls: [FUN_1070_2a26, KERNEL::LOCALUNLOCK, FUN_1058_0314, KERNEL::LOCALLOCK, FUN_1068_0b7c]
// Callers: [FUN_1068_07c2]

int * __stdcall16far FUN_1070_193e(uint param_1,uint param_2,uint param_3,int *param_4)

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
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1070_1995;
  while( true ) {
    if ((param_1 & 1) != 0) {
      param_3 = 0;
    }
    iVar3 = param_3 * 10;
    if ((*(int *)(iVar3 + 0x1abe) != 0 || *(int *)(iVar3 + 0x1abc) != 0) || ((param_1 & 6) == 0))
    break;
LAB_1070_1995:
    iVar3 = FUN_1058_0314(5);
    if (iVar3 == 0) {
      param_3 = 1;
    }
    else {
      param_3 = FUN_1070_2a26(param_1,0x27,0x1c8,0x1058,param_2);
      param_3 = param_3 & 0xff;
    }
  }
  *puVar2 = 2;
  puVar2[1] = (char)param_3;
  puVar2[8] = puVar2[8] | 0x10;
  *(uint *)(puVar2 + 8) = *(uint *)(puVar2 + 8) & 0xff7f | 0x40;
  if (param_3 == 1) {
    pbVar6 = (byte *)&DAT_10f8_063c;
    iVar7 = 0;
    do {
      if ((param_2 >> 1) + 1 < (uint)*pbVar6) break;
      iVar7 = iVar7 + 1;
      pbVar6 = pbVar6 + 0xc;
    } while (pbVar6 < (byte *)0x7bc);
    do {
      uVar8 = 0x1058;
      local_8 = FUN_1058_0314(iVar7);
    } while (*(char *)(local_8 * 0xc + 0x63e) == -2);
    uVar5 = (uint)*(byte *)(local_8 * 0xc + 0x63c);
    *(uint *)(puVar2 + 2) = uVar5 * uVar5 * 400;
    *(undefined2 *)(puVar2 + 4) = 0;
  }
  else {
    local_8 = *(int *)(iVar3 + 0x1ab8);
    uVar8 = 0x1070;
    uVar1 = *(undefined2 *)(iVar3 + 0x1abe);
    *(undefined2 *)(puVar2 + 2) = *(undefined2 *)(iVar3 + 0x1abc);
    *(undefined2 *)(puVar2 + 4) = uVar1;
  }
  LOCALUNLOCK(uVar8,param_4,piVar4);
  piVar4 = param_4;
  if (*(int *)(iVar3 + 0x1ab6) != 0) {
    iVar3 = FUN_1068_0b7c(0,*(undefined2 *)(iVar3 + 0x1aba),0,local_8,*(int *)(iVar3 + 0x1ab6),4,
                          param_4);
    piVar4 = (int *)0x0;
    if (iVar3 != 0) {
      *(uint *)(*param_4 + 8) = *(uint *)(*param_4 + 8) & 0xfbff | 0x200;
      piVar4 = param_4;
    }
  }
  return piVar4;
}


