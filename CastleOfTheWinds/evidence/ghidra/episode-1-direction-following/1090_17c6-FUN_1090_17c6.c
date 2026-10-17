// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:17c6; signature and types are provisional.
// Calls: [FUN_1090_1b1a, FUN_1050_1546, FUN_1058_1140, FUN_1090_18fe]
// Callers: [FUN_1090_0874]

void __stdcall16far FUN_1090_17c6(int param_1)

{
  uint *puVar1;
  uint uVar2;
  byte bVar3;
  int iVar4;
  int iVar5;
  uint uVar6;
  int unaff_BP;
  undefined2 local_e;
  undefined2 local_c;
  uint local_a;
  int local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  bVar3 = *(byte *)(param_1 + 0x16);
  local_6 = (uint)*(byte *)(param_1 + 0x17);
  FUN_1050_1546(*(undefined1 *)(param_1 + 0x15),local_6,(uint)bVar3,&local_e,&local_c);
  iVar4 = FUN_1090_1b1a(2,local_e,local_c,param_1);
  if (iVar4 == 0) {
    iVar4 = 1;
    local_a = (uint)bVar3;
    do {
      FUN_1050_1546((int)((uint)*(byte *)(param_1 + 0x15) + iVar4) % 8,local_6,local_a,&local_e,
                    &local_c);
      iVar5 = FUN_1090_1b1a(2,local_e,local_c,param_1);
      if (iVar5 != 0) goto LAB_1090_180f;
      FUN_1050_1546((int)(((uint)*(byte *)(param_1 + 0x15) - iVar4) + 8) % 8,local_6,local_a,
                    &local_e,&local_c);
      iVar5 = FUN_1090_1b1a(2,local_e,local_c,param_1);
      if (iVar5 != 0) goto LAB_1090_180f;
      iVar4 = iVar4 + 1;
    } while (iVar4 < 4);
    local_8 = iVar4;
    FUN_1050_1546((int)(((uint)*(byte *)(param_1 + 0x15) - iVar4) + 8) % 8,local_6,local_a,&local_e,
                  &local_c);
    iVar4 = FUN_1090_1b1a(2,local_e,local_c,param_1);
    if (iVar4 == 0) {
      *(undefined1 *)(param_1 + 0x15) = 0xff;
      uVar6 = FUN_1058_1140(param_1,0x32);
      puVar1 = (uint *)(param_1 + 0xe);
      uVar2 = *puVar1;
      *puVar1 = *puVar1 + uVar6;
      *(int *)(param_1 + 0x10) = *(int *)(param_1 + 0x10) + (uint)CARRY2(uVar2,uVar6);
      return;
    }
  }
LAB_1090_180f:
  FUN_1090_18fe(local_e,local_c,param_1);
  return;
}


