// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3986; signature and types are provisional.
// Calls: [FUN_1078_3abe, FUN_1038_175a, FUN_1078_3cda, FUN_1040_113e]
// Callers: [FUN_1078_1142]

void __stdcall16far FUN_1078_3986(int param_1)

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
  uStack_4 = 0x10d8;
  bVar3 = *(byte *)(param_1 + 0x16);
  local_6 = (uint)*(byte *)(param_1 + 0x17);
  FUN_1038_175a(*(undefined1 *)(param_1 + 0x15),local_6,(uint)bVar3,&local_e,&local_c);
  iVar4 = FUN_1078_3cda(2,local_e,local_c,param_1);
  if (iVar4 == 0) {
    iVar4 = 1;
    local_a = (uint)bVar3;
    do {
      FUN_1038_175a((int)((uint)*(byte *)(param_1 + 0x15) + iVar4) % 8,local_6,local_a,&local_e,
                    &local_c);
      iVar5 = FUN_1078_3cda(2,local_e,local_c,param_1);
      if (iVar5 != 0) goto LAB_1078_39cf;
      FUN_1038_175a((int)(((uint)*(byte *)(param_1 + 0x15) - iVar4) + 8) % 8,local_6,local_a,
                    &local_e,&local_c);
      iVar5 = FUN_1078_3cda(2,local_e,local_c,param_1);
      if (iVar5 != 0) goto LAB_1078_39cf;
      iVar4 = iVar4 + 1;
    } while (iVar4 < 4);
    local_8 = iVar4;
    FUN_1038_175a((int)(((uint)*(byte *)(param_1 + 0x15) - iVar4) + 8) % 8,local_6,local_a,&local_e,
                  &local_c);
    iVar4 = FUN_1078_3cda(2,local_e,local_c,param_1);
    if (iVar4 == 0) {
      *(undefined1 *)(param_1 + 0x15) = 0xff;
      uVar6 = FUN_1040_113e(param_1,0x32);
      puVar1 = (uint *)(param_1 + 0xe);
      uVar2 = *puVar1;
      *puVar1 = *puVar1 + uVar6;
      *(int *)(param_1 + 0x10) = *(int *)(param_1 + 0x10) + (uint)CARRY2(uVar2,uVar6);
      return;
    }
  }
LAB_1078_39cf:
  FUN_1078_3abe(local_e,local_c,param_1);
  return;
}


