// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:18fe; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, FUN_1088_1a2a, FUN_1048_0298, FUN_10a0_1326, FUN_1088_0000, FUN_1090_2bae, FUN_1090_2c0c, FUN_10a0_14ce, KERNEL::LOCALUNLOCK, FUN_1058_1140, FUN_1088_0196]
// Callers: [FUN_1090_17c6, FUN_10a8_359c, FUN_1090_15d4, FUN_1098_12a6, FUN_1050_0494, FUN_1090_27de, FUN_1090_14b2]

void __stdcall16far FUN_1090_18fe(int param_1,int param_2,int param_3)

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
  uStack_4 = 0x10f8;
  local_8 = (uint)*(byte *)(param_3 + 0x16);
  local_c = (uint)*(byte *)(param_3 + 0x17);
  iVar3 = (param_2 * 0x40 + param_1) * 3;
  if (*(char *)(iVar3 + 0xce2) == '\x10') {
    iVar7 = FUN_1090_2c0c(0,2,param_3);
    *(undefined2 *)(iVar3 + 0xce2) =
         CONCAT11(*(undefined1 *)(iVar3 + 0xce3),(-(iVar7 == 0) & 0x19U) + 0x11);
    FUN_10a0_1326(1,param_1,param_2);
    uVar6 = FUN_1058_1140(param_3,0x32);
    puVar1 = (uint *)(param_3 + 0xe);
    uVar5 = *puVar1;
    *puVar1 = *puVar1 + uVar6;
    *(int *)(param_3 + 0x10) = *(int *)(param_3 + 0x10) + (uint)CARRY2(uVar5,uVar6);
    iVar3 = FUN_10a0_14ce(DAT_10f8_4d1d,DAT_10f8_4d1c,param_1,param_2);
    if (iVar3 == 0) {
      return;
    }
    iVar3 = FUN_1090_2c0c(0,2,param_3);
    FUN_1048_0298(1,(-(uint)(iVar3 == 0) & 1) + 0x33e);
    return;
  }
  if (*(char *)(param_3 + 0x16) == -1) {
    iVar7 = 0;
    local_6 = (undefined2 *)0x0;
  }
  else {
    local_10 = (uint)*(byte *)((local_8 * 0x40 + local_c) * 3 + 0xce4);
    iVar7 = ((undefined2 *)&DAT_10f8_4960)[local_10];
    unaff_CS = 0x2cf0;
    local_6 = (undefined2 *)LOCALLOCK();
    *local_6 = 0;
  }
  local_a = (uint)*(byte *)(iVar3 + 0xce4);
  if (local_a == 0) {
    local_e = (undefined2 *)0x0;
    local_12 = 0;
  }
  else {
    local_12 = ((undefined2 *)&DAT_10f8_4960)[local_a];
    local_e = (undefined2 *)LOCALLOCK(unaff_CS,local_12);
    unaff_CS = 0x2cf0;
  }
  if (local_6 != (undefined2 *)0x0) {
    unaff_CS = 0x1088;
    iVar4 = FUN_1088_1a2a(local_6);
    if (iVar4 != 0) {
      *(undefined1 *)((local_8 * 0x40 + local_c) * 3 + 0xce4) = 0;
      uVar8 = unaff_CS;
      if (local_12 != 0) {
        LOCALUNLOCK(0x1088,iVar7);
        FUN_1088_0196(local_10);
        uVar8 = 0x1088;
      }
      goto LAB_1090_1a7b;
    }
  }
  uVar8 = unaff_CS;
  if (iVar7 != 0) {
    uVar8 = 0x2cf0;
    LOCALUNLOCK(unaff_CS,iVar7);
    local_6 = (undefined2 *)0x0;
  }
LAB_1090_1a7b:
  if (local_12 == 0) {
    if (local_6 == (undefined2 *)0x0) {
      uVar5 = FUN_1088_0000(&local_12);
      uVar5 = uVar5 & 0xff;
      if (uVar5 == 0) {
        return;
      }
      uVar8 = 0x2cf0;
      local_e = (undefined2 *)LOCALLOCK(0x1088,local_12);
    }
    else {
      local_e = local_6;
      local_a = local_10;
      uVar5 = local_10;
      local_12 = iVar7;
    }
    *(undefined1 *)(iVar3 + 0xce4) = (char)uVar5;
  }
  *local_e = *(undefined2 *)(param_3 + 0x1c);
  *(undefined1 *)(param_3 + 0x16) = (undefined1)param_2;
  *(undefined1 *)(param_3 + 0x17) = (undefined1)param_1;
  if (local_8 == 0xff) {
    *(undefined1 *)(param_3 + 0x15) = 0xff;
  }
  else {
    uVar2 = FUN_1090_2bae(param_1,param_2,local_c,local_8);
    *(undefined1 *)(param_3 + 0x15) = uVar2;
  }
  LOCALUNLOCK(uVar8,local_12);
  uVar6 = FUN_1058_1140(param_3,0x32);
  puVar1 = (uint *)(param_3 + 0xe);
  uVar5 = *puVar1;
  *puVar1 = *puVar1 + uVar6;
  *(int *)(param_3 + 0x10) = *(int *)(param_3 + 0x10) + (uint)CARRY2(uVar5,uVar6);
  return;
}


