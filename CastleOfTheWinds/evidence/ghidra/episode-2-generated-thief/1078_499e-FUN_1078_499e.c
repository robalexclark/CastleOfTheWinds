// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:499e; signature and types are provisional.
// Calls: [FUN_1048_4fd4, FUN_1088_144e, FUN_1090_2006, FUN_1040_113e, FUN_1078_3abe, FUN_1068_070a, FUN_1068_0000, FUN_1090_1602, FUN_1078_484a, FUN_1090_122c]
// Callers: [FUN_1078_3074, FUN_1078_2206, FUN_1078_1d60]

undefined2 __stdcall16far FUN_1078_499e(undefined2 param_1,int param_2)

{
  uint *puVar1;
  uint uVar2;
  int iVar3;
  undefined2 uVar4;
  uint uVar5;
  int iVar6;
  int unaff_BP;
  undefined1 uVar7;
  undefined2 uVar8;
  undefined1 local_92 [128];
  undefined2 local_12;
  undefined2 local_10;
  undefined2 local_e;
  undefined2 local_c;
  undefined2 local_a;
  undefined2 local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_12 = 0x32;
  local_8 = 0;
  switch(param_1) {
  case 0:
    FUN_1048_4fd4(0,0,0,0,0x1fe,0x2b,local_92);
    FUN_1090_1602(0,DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(param_2 + 0x17),
                  *(undefined1 *)(param_2 + 0x16));
    uVar8 = 6;
    uVar4 = 0x1fe;
    break;
  default:
    goto switchD_1078_49c6_caseD_1;
  case 2:
    if (*(int *)(param_2 + 4) <= *(int *)(param_2 + 2)) goto switchD_1078_49c6_caseD_1;
    iVar3 = *(int *)(param_2 + 4) / 5;
    if (iVar3 < 8) {
      iVar3 = 8;
    }
    goto LAB_1078_4a4a;
  case 3:
    uVar7 = *(undefined1 *)(param_2 + 0x16);
    local_6 = (uint)*(byte *)(param_2 + 0x17);
    FUN_1090_122c(&local_c,&local_a,local_6,uVar7);
    local_10 = local_c;
    local_e = local_a;
    goto LAB_1078_4a84;
  case 4:
    FUN_1048_4fd4(0,0,0,0,0x20a,0x2b,local_92);
    FUN_1090_1602(1,DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(param_2 + 0x17),
                  *(undefined1 *)(param_2 + 0x16));
    uVar8 = 8;
    uVar4 = 0x20a;
    break;
  case 5:
    FUN_1048_4fd4(0,0,0,0,0x20b,0x2b,local_92);
    FUN_1090_1602(2,DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(param_2 + 0x17),
                  *(undefined1 *)(param_2 + 0x16));
    uVar8 = 10;
    uVar4 = 0x20b;
    break;
  case 6:
    FUN_1048_4fd4(0,0,0,0,0x20c,0x2b,local_92);
    FUN_1090_1602(3,DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(param_2 + 0x17),
                  *(undefined1 *)(param_2 + 0x16));
    uVar8 = 0xc;
    uVar4 = 0x20c;
    break;
  case 7:
    if (*(int *)(param_2 + 4) <= *(int *)(param_2 + 2)) goto switchD_1078_49c6_caseD_1;
    iVar3 = (*(int *)(param_2 + 4) << 1) / 5;
    if (iVar3 < 0x10) {
      iVar3 = 0x10;
    }
LAB_1078_4a4a:
    iVar6 = *(int *)(param_2 + 4) - *(int *)(param_2 + 2);
    if (iVar3 < iVar6) {
      iVar6 = iVar3;
    }
    *(int *)(param_2 + 2) = *(int *)(param_2 + 2) + iVar6;
    goto switchD_1078_49c6_caseD_1;
  case 8:
    uVar7 = *(undefined1 *)(param_2 + 0x16);
    local_6 = (uint)*(byte *)(param_2 + 0x17);
    FUN_1090_2006(&local_10,&local_e,local_6,uVar7);
LAB_1078_4a84:
    FUN_1078_3abe(local_10,local_e,param_2);
    FUN_1088_144e(local_6,uVar7,param_2);
    local_12 = 0;
    goto switchD_1078_49c6_caseD_1;
  case 9:
    FUN_1068_070a(1,0,0,0,0x32,0x40);
    FUN_1068_0000(0,0,0xffce,0x40,10,(undefined2 *)&DAT_10d8_4dec,(undefined2 *)&DAT_10d8_4f1e);
    goto switchD_1078_49c6_caseD_1;
  case 10:
    uVar4 = 0x7c;
    goto LAB_1078_4be9;
  case 0xb:
    uVar4 = 0x7d;
LAB_1078_4be9:
    FUN_1068_070a(1,0,0,0,1,uVar4);
    local_8 = 1;
    goto switchD_1078_49c6_caseD_1;
  }
  FUN_1078_484a(uVar4,uVar8);
  DAT_10d8_4e2e = DAT_10d8_4e2e + -10;
switchD_1078_49c6_caseD_1:
  uVar5 = FUN_1040_113e(param_2,local_12);
  puVar1 = (uint *)(param_2 + 0xe);
  uVar2 = *puVar1;
  *puVar1 = *puVar1 + uVar5;
  *(int *)(param_2 + 0x10) = *(int *)(param_2 + 0x10) + (uint)CARRY2(uVar2,uVar5);
  return local_8;
}


