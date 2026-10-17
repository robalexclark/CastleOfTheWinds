// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:2044; signature and types are provisional.
// Calls: [FUN_1090_2bae, FUN_1048_0298, FUN_1038_0ad6, FUN_10a0_1326, FUN_1058_1628, FUN_1090_2764, FUN_1090_224c, FUN_1048_1120, FUN_1048_0f08, FUN_1090_21b4, FUN_1000_1e2e, FUN_1058_1140]
// Callers: [FUN_1090_1fd8, FUN_1090_0f48, FUN_1090_0d76]

void __stdcall16far FUN_1090_2044(int param_1,int param_2,int param_3)

{
  uint *puVar1;
  int iVar2;
  uint uVar3;
  uint uVar4;
  int unaff_BP;
  int local_e;
  int local_c;
  uint local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_e = 0;
  local_8 = FUN_1090_2764(*(byte *)(param_2 + 1) >> 1);
  DAT_10f8_0330 = 0;
  if (DAT_10f8_0098 == 1) {
    FUN_1038_0ad6();
  }
  FUN_1000_1e2e(*(undefined2 *)((uint)*(byte *)(param_3 + 1) * 0x12 + 0xc5));
  local_6 = 0;
  local_c = 0;
  local_a = *(byte *)(param_2 + 3) & 0xf;
  if ((*(byte *)(param_2 + 3) & 0xf) != 0) {
    do {
      iVar2 = FUN_1090_21b4(param_2,param_3);
      if (iVar2 == 0) {
        if (local_8 == 0) {
          FUN_1048_1120(param_2,param_3);
        }
      }
      else {
        if (local_8 == 0) {
          FUN_1048_0f08(1,1,param_2,param_3);
        }
        FUN_1090_224c(&local_e,param_2,param_3);
        local_c = local_c + 1;
      }
    } while ((DAT_10f8_4eb6 != '\x04') && (local_6 = local_6 + 1, local_6 < (int)local_a));
  }
  if (local_8 != 0) {
    if (((int)local_a < 2) && (local_c == 0)) {
      if (local_a == 1) {
        FUN_1048_1120(param_2,param_3);
      }
    }
    else {
      FUN_1048_0f08(local_c,local_a,param_2,param_3);
    }
  }
  if (local_e != 0) {
    FUN_1048_0298(0,local_e);
  }
  if (param_1 != 0) {
    uVar3 = FUN_1058_1140(param_3,0x32);
    puVar1 = (uint *)(param_3 + 0xe);
    uVar4 = *puVar1;
    *puVar1 = *puVar1 + uVar3;
    *(int *)(param_3 + 0x10) = *(int *)(param_3 + 0x10) + (uint)CARRY2(uVar4,uVar3);
    DAT_10f8_4d28 = DAT_10f8_4d28 + -10;
  }
  uVar4 = FUN_1090_2bae(DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(param_3 + 0x17),
                        *(undefined1 *)(param_3 + 0x16));
  if (*(byte *)(param_3 + 0x15) != uVar4) {
    *(undefined1 *)(param_3 + 0x15) = (char)uVar4;
    iVar2 = FUN_1058_1628(0,*(undefined1 *)(param_3 + 0x17),*(undefined1 *)(param_3 + 0x16),param_3)
    ;
    if (iVar2 != 0) {
      FUN_10a0_1326(0,*(undefined1 *)(param_3 + 0x17),*(undefined1 *)(param_3 + 0x16));
    }
  }
  return;
}


