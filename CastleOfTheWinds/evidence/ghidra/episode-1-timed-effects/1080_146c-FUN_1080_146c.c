// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:146c; signature and types are provisional.
// Calls: [FUN_1060_4d72, FUN_1048_00ca, FUN_1048_0298]
// Callers: [FUN_10a8_13a4, FUN_1080_070a, FUN_10a8_116a]

void __stdcall16far FUN_1080_146c(undefined2 param_1,int param_2,int param_3)

{
  undefined2 uVar1;
  int unaff_BP;
  undefined2 uVar2;
  int iVar3;
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  switch(param_3) {
  case 0:
  case 1:
  case 2:
  case 3:
  case 4:
  case 5:
  case 6:
    if (((undefined2 *)&DAT_10f8_4918)[param_3] == 0) {
      if (0 < param_2) goto LAB_1080_14cf;
LAB_1080_14db:
      uVar2 = 0x353;
    }
    else {
      if ((int)((undefined2 *)&DAT_10f8_4918)[param_3] < 1) goto LAB_1080_14db;
LAB_1080_14cf:
      uVar2 = 0x354;
    }
    if (((undefined2 *)&DAT_10f8_4918)[param_3] * param_2 < 0) {
      uVar1 = 0x35e;
    }
    else {
      uVar1 = 0x35f;
    }
    FUN_1060_4d72(0,0,*(undefined2 *)(param_3 * 2 + 0x1589),uVar2,uVar1,0x6a,local_54);
    FUN_1048_00ca(param_1,local_54);
  default:
    goto switchD_1080_1488_caseD_7;
  case 0xb:
    iVar3 = 0;
    break;
  case 0xc:
    iVar3 = 1;
    break;
  case 0xd:
    iVar3 = 2;
    break;
  case 0x15:
    iVar3 = 3;
  }
  if ((((undefined2 *)&DAT_10f8_4918)[param_3] == 0) && (0 < param_2)) {
    uVar2 = *(undefined2 *)(iVar3 * 2 + 0x1581);
  }
  else {
    if (((undefined2 *)&DAT_10f8_4918)[param_3] + param_2 != 0) goto switchD_1080_1488_caseD_7;
    uVar2 = *(undefined2 *)(iVar3 * 2 + 0x1597);
  }
  FUN_1048_0298(param_1,uVar2);
switchD_1080_1488_caseD_7:
  ((undefined2 *)&DAT_10f8_4918)[param_3] = ((undefined2 *)&DAT_10f8_4918)[param_3] + param_2;
  return;
}


