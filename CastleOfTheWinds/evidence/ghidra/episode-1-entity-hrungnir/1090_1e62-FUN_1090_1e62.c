// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:1e62; signature and types are provisional.
// Calls: [FUN_10a0_1326, FUN_1060_4d72, FUN_1048_00ca, FUN_10a0_1cc2, FUN_1058_1628, FUN_1090_21b4, FUN_1048_0298, FUN_1090_30a4, FUN_1058_1140, FUN_1090_2bae, FUN_1038_0ad6, FUN_1090_224c, FUN_1048_0f08]
// Callers: [FUN_1090_0874]

void __stdcall16far FUN_1090_1e62(int param_1)

{
  uint *puVar1;
  undefined2 uVar2;
  uint uVar3;
  uint uVar4;
  int unaff_BP;
  int iVar5;
  undefined2 uVar6;
  undefined1 *puVar7;
  undefined1 local_10e [256];
  int local_e;
  int local_c;
  uint local_a;
  int local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;

  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar5 = param_1 + 0x22;
  local_e = 0;
  DAT_10f8_0330 = 0;
  if (DAT_10f8_0098 == 1) {
    FUN_1038_0ad6();
  }
  uVar4 = 0;
  if (*(char *)(param_1 + 0x12) != '\0') {
    do {
      if ((*(byte *)(iVar5 + 1) & 1) != 0) break;
      iVar5 = iVar5 + 4;
      uVar4 = uVar4 + 1;
    } while (uVar4 < *(byte *)(param_1 + 0x12));
  }
  local_8 = 0;
  uVar4 = *(byte *)(iVar5 + 3) & 0xf;
  local_c = iVar5;
  if ((*(byte *)(iVar5 + 3) & 0xf) != 0) {
    local_6 = 0;
    uVar3 = 0;
    local_a = uVar4;
    do {
      if (uVar3 == 0) {
        FUN_10a0_1cc2(param_1);
      }
      iVar5 = FUN_1090_21b4(local_c,param_1);
      if (iVar5 != 0) {
        FUN_1090_224c(&local_e,local_c,param_1);
        local_8 = local_8 + 1;
      }
      uVar4 = local_a;
    } while ((DAT_10f8_4eb6 != '\x04') && (uVar3 = uVar3 + 1, uVar3 < local_a));
  }
  if ((uVar4 < 2) && (local_8 == 0)) {
    if (uVar4 == 1) {
      puVar7 = local_10e;
      uVar6 = 0x1b;
      uVar2 = FUN_1090_30a4(0,*(undefined1 *)(param_1 + 1));
      uVar2 = FUN_1060_4d72(0,0,0,0,uVar2,uVar6,puVar7);
      FUN_1048_00ca(1,uVar2);
    }
  }
  else {
    FUN_1048_0f08(local_8,uVar4,local_c,param_1);
  }
  if (local_e != 0) {
    FUN_1048_0298(0,local_e);
  }
  uVar3 = FUN_1058_1140(param_1,0x32);
  puVar1 = (uint *)(param_1 + 0xe);
  uVar4 = *puVar1;
  *puVar1 = *puVar1 + uVar3;
  *(int *)(param_1 + 0x10) = *(int *)(param_1 + 0x10) + (uint)CARRY2(uVar4,uVar3);
  uVar4 = FUN_1090_2bae(DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(param_1 + 0x17),
                        *(undefined1 *)(param_1 + 0x16));
  if (*(byte *)(param_1 + 0x15) != uVar4) {
    *(undefined1 *)(param_1 + 0x15) = (char)uVar4;
    iVar5 = FUN_1058_1628(0,*(undefined1 *)(param_1 + 0x17),*(undefined1 *)(param_1 + 0x16),param_1)
    ;
    if (iVar5 != 0) {
      FUN_10a0_1326(0,*(undefined1 *)(param_1 + 0x17),*(undefined1 *)(param_1 + 0x16));
    }
  }
  DAT_10f8_4d28 = DAT_10f8_4d28 + -10;
  return;
}
