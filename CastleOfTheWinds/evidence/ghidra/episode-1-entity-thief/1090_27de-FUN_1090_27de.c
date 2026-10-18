// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:27de; signature and types are provisional.
// Calls: [FUN_10a0_1418, FUN_10a8_2006, FUN_10a8_1602, FUN_1090_18fe, FUN_1058_1140, FUN_1060_4d72, FUN_1090_268a, FUN_10a8_122c, FUN_1080_070a, FUN_1080_0000]
// Callers: [FUN_1090_1140]

undefined2 __stdcall16far FUN_1090_27de(undefined2 param_1,int param_2)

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
  uStack_4 = 0x10f8;
  local_12 = 0x32;
  local_8 = 0;
  switch(param_1) {
  case 0:
    FUN_1060_4d72(0,0,0,0,0x1fe,0x2b,local_92);
    FUN_10a8_1602(0,DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(param_2 + 0x17),
                  *(undefined1 *)(param_2 + 0x16));
    uVar8 = 6;
    uVar4 = 0x1fe;
    break;
  default:
    goto switchD_1090_2806_caseD_1;
  case 2:
    if (*(int *)(param_2 + 4) <= *(int *)(param_2 + 2)) goto switchD_1090_2806_caseD_1;
    iVar3 = *(int *)(param_2 + 4) / 5;
    if (iVar3 < 8) {
      iVar3 = 8;
    }
    goto LAB_1090_288a;
  case 3:
    uVar7 = *(undefined1 *)(param_2 + 0x16);
    local_6 = (uint)*(byte *)(param_2 + 0x17);
    FUN_10a8_122c(&local_c,&local_a,local_6,uVar7);
    local_10 = local_c;
    local_e = local_a;
    goto LAB_1090_28c4;
  case 4:
    FUN_1060_4d72(0,0,0,0,0x20a,0x2b,local_92);
    FUN_10a8_1602(1,DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(param_2 + 0x17),
                  *(undefined1 *)(param_2 + 0x16));
    uVar8 = 8;
    uVar4 = 0x20a;
    break;
  case 5:
    FUN_1060_4d72(0,0,0,0,0x20b,0x2b,local_92);
    FUN_10a8_1602(2,DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(param_2 + 0x17),
                  *(undefined1 *)(param_2 + 0x16));
    uVar8 = 10;
    uVar4 = 0x20b;
    break;
  case 6:
    FUN_1060_4d72(0,0,0,0,0x20c,0x2b,local_92);
    FUN_10a8_1602(3,DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(param_2 + 0x17),
                  *(undefined1 *)(param_2 + 0x16));
    uVar8 = 0xc;
    uVar4 = 0x20c;
    break;
  case 7:
    if (*(int *)(param_2 + 4) <= *(int *)(param_2 + 2)) goto switchD_1090_2806_caseD_1;
    iVar3 = (*(int *)(param_2 + 4) << 1) / 5;
    if (iVar3 < 0x10) {
      iVar3 = 0x10;
    }
LAB_1090_288a:
    iVar6 = *(int *)(param_2 + 4) - *(int *)(param_2 + 2);
    if (iVar3 < iVar6) {
      iVar6 = iVar3;
    }
    *(int *)(param_2 + 2) = *(int *)(param_2 + 2) + iVar6;
    goto switchD_1090_2806_caseD_1;
  case 8:
    uVar7 = *(undefined1 *)(param_2 + 0x16);
    local_6 = (uint)*(byte *)(param_2 + 0x17);
    FUN_10a8_2006(&local_10,&local_e,local_6,uVar7);
LAB_1090_28c4:
    FUN_1090_18fe(local_10,local_e,param_2);
    FUN_10a0_1418(local_6,uVar7,param_2);
    local_12 = 0;
    goto switchD_1090_2806_caseD_1;
  case 9:
    FUN_1080_070a(1,0,0,0,0x32,0x40);
    FUN_1080_0000(0,0,0xffce,0x40,10,(undefined2 *)&DAT_10f8_4ce6,(undefined2 *)&DAT_10f8_4e1e);
    goto switchD_1090_2806_caseD_1;
  case 10:
    uVar4 = 0x7c;
    goto LAB_1090_2a29;
  case 0xb:
    uVar4 = 0x7d;
LAB_1090_2a29:
    FUN_1080_070a(1,0,0,0,1,uVar4);
    local_8 = 1;
    goto switchD_1090_2806_caseD_1;
  }
  FUN_1090_268a(uVar4,uVar8);
  DAT_10f8_4d28 = DAT_10f8_4d28 + -10;
switchD_1090_2806_caseD_1:
  uVar5 = FUN_1058_1140(param_2,local_12);
  puVar1 = (uint *)(param_2 + 0xe);
  uVar2 = *puVar1;
  *puVar1 = *puVar1 + uVar5;
  *(int *)(param_2 + 0x10) = *(int *)(param_2 + 0x10) + (uint)CARRY2(uVar2,uVar5);
  return local_8;
}
