// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3abe; signature and types are provisional.
// Calls: [FUN_1088_135c, KERNEL::LOCALLOCK, FUN_1070_01c6, FUN_1070_0000, FUN_1070_1afa, FUN_1078_50d6, FUN_1030_0298, FUN_1078_5078, KERNEL::LOCALUNLOCK, FUN_1040_113e, FUN_1088_1504]
// Callers: [FUN_1038_07d4, FUN_1078_3672, FUN_1078_499e, FUN_1090_355a, FUN_1038_2012, FUN_1078_3794, FUN_1078_3986, FUN_1080_1d06]

void __stdcall16far FUN_1078_3abe(int param_1,int param_2,int param_3)

{
  uint *puVar1;
  undefined1 uVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  uint uVar6;
  int unaff_BP;
  int iVar7;
  undefined2 unaff_CS;
  undefined2 uVar8;
  int local_12;
  uint local_10;
  undefined2 *local_e;
  uint local_c;
  uint local_a;
  uint local_8;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_8 = (uint)*(byte *)(param_3 + 0x16);
  local_c = (uint)*(byte *)(param_3 + 0x17);
  iVar3 = (param_2 * 0x40 + param_1) * 3;
  if (*(char *)(iVar3 + 0xcf2) == '\x10') {
    iVar7 = FUN_1078_50d6(0,2,param_3);
    *(undefined2 *)(iVar3 + 0xcf2) =
         CONCAT11(*(undefined1 *)(iVar3 + 0xcf3),(-(iVar7 == 0) & 0x19U) + 0x11);
    FUN_1088_135c(1,param_1,param_2);
    uVar6 = FUN_1040_113e(param_3,0x32);
    puVar1 = (uint *)(param_3 + 0xe);
    uVar5 = *puVar1;
    *puVar1 = *puVar1 + uVar6;
    *(int *)(param_3 + 0x10) = *(int *)(param_3 + 0x10) + (uint)CARRY2(uVar5,uVar6);
    iVar3 = FUN_1088_1504(DAT_10d8_4e23,DAT_10d8_4e22,param_1,param_2);
    if (iVar3 == 0) {
      return;
    }
    iVar3 = FUN_1078_50d6(0,2,param_3);
    FUN_1030_0298(1,(-(uint)(iVar3 == 0) & 1) + 0x33e);
    return;
  }
  if (*(char *)(param_3 + 0x16) == -1) {
    iVar7 = 0;
    local_6 = (undefined2 *)0x0;
  }
  else {
    local_10 = (uint)*(byte *)((local_8 * 0x40 + local_c) * 3 + 0xcf4);
    iVar7 = ((undefined2 *)&DAT_10d8_4a66)[local_10];
    unaff_CS = 0x32f0;
    local_6 = (undefined2 *)LOCALLOCK();
    *local_6 = 0;
  }
  local_a = (uint)*(byte *)(iVar3 + 0xcf4);
  if (local_a == 0) {
    local_e = (undefined2 *)0x0;
    local_12 = 0;
  }
  else {
    local_12 = ((undefined2 *)&DAT_10d8_4a66)[local_a];
    local_e = (undefined2 *)LOCALLOCK(unaff_CS,local_12);
    unaff_CS = 0x32f0;
  }
  if (local_6 != (undefined2 *)0x0) {
    unaff_CS = 0x1070;
    iVar4 = FUN_1070_1afa(local_6);
    if (iVar4 != 0) {
      *(undefined1 *)((local_8 * 0x40 + local_c) * 3 + 0xcf4) = 0;
      uVar8 = unaff_CS;
      if (local_12 != 0) {
        LOCALUNLOCK(0x1070,iVar7);
        FUN_1070_01c6(local_10);
        uVar8 = 0x1070;
      }
      goto LAB_1078_3c3b;
    }
  }
  uVar8 = unaff_CS;
  if (iVar7 != 0) {
    uVar8 = 0x32f0;
    LOCALUNLOCK(unaff_CS,iVar7);
    local_6 = (undefined2 *)0x0;
  }
LAB_1078_3c3b:
  if (local_12 == 0) {
    if (local_6 == (undefined2 *)0x0) {
      uVar5 = FUN_1070_0000(&local_12);
      uVar5 = uVar5 & 0xff;
      if (uVar5 == 0) {
        return;
      }
      uVar8 = 0x32f0;
      local_e = (undefined2 *)LOCALLOCK(0x1070,local_12);
    }
    else {
      local_e = local_6;
      local_a = local_10;
      uVar5 = local_10;
      local_12 = iVar7;
    }
    *(undefined1 *)(iVar3 + 0xcf4) = (char)uVar5;
  }
  *local_e = *(undefined2 *)(param_3 + 0x1c);
  *(undefined1 *)(param_3 + 0x16) = (undefined1)param_2;
  *(undefined1 *)(param_3 + 0x17) = (undefined1)param_1;
  if (local_8 == 0xff) {
    *(undefined1 *)(param_3 + 0x15) = 0xff;
  }
  else {
    uVar2 = FUN_1078_5078(param_1,param_2,local_c,local_8);
    *(undefined1 *)(param_3 + 0x15) = uVar2;
  }
  LOCALUNLOCK(uVar8,local_12);
  uVar6 = FUN_1040_113e(param_3,0x32);
  puVar1 = (uint *)(param_3 + 0xe);
  uVar5 = *puVar1;
  *puVar1 = *puVar1 + uVar6;
  *(int *)(param_3 + 0x10) = *(int *)(param_3 + 0x10) + (uint)CARRY2(uVar5,uVar6);
  return;
}


