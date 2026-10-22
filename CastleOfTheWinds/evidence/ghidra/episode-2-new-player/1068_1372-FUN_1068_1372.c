// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:1372; signature and types are provisional.
// Calls: [FUN_1030_0298, FUN_1048_4fd4, FUN_1030_00ca]
// Callers: [FUN_1090_116a, FUN_1090_13a4, FUN_1068_070a]

void __stdcall16far FUN_1068_1372(undefined2 param_1,int param_2,int param_3)

{
  undefined2 uVar1;
  int unaff_BP;
  undefined2 uVar2;
  int iVar3;
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  switch(param_3) {
  case 0:
  case 1:
  case 2:
  case 3:
  case 4:
  case 5:
  case 6:
    iVar3 = param_3 * 2;
    if (*(int *)((undefined1 *)&DAT_10d8_4a1e + iVar3) == 0) {
      if (0 < param_2) goto LAB_1068_13d5;
LAB_1068_13e1:
      uVar2 = 0x353;
    }
    else {
      if (*(int *)((undefined1 *)&DAT_10d8_4a1e + iVar3) < 1) goto LAB_1068_13e1;
LAB_1068_13d5:
      uVar2 = 0x354;
    }
    if (*(int *)((undefined1 *)&DAT_10d8_4a1e + iVar3) * param_2 < 0) {
      uVar1 = 0x35e;
    }
    else {
      uVar1 = 0x35f;
    }
    FUN_1048_4fd4(0,0,*(undefined2 *)(iVar3 + 0x148f),uVar2,uVar1,0x6a,local_54);
    FUN_1030_00ca(param_1,local_54);
  default:
    goto switchD_1068_138e_caseD_7;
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
  if ((*(int *)((undefined1 *)&DAT_10d8_4a1e + param_3 * 2) == 0) && (0 < param_2)) {
    uVar2 = *(undefined2 *)(iVar3 * 2 + 0x1487);
  }
  else {
    if (*(int *)((undefined1 *)&DAT_10d8_4a1e + param_3 * 2) + param_2 != 0)
    goto switchD_1068_138e_caseD_7;
    uVar2 = *(undefined2 *)(iVar3 * 2 + 0x149d);
  }
  FUN_1030_0298(param_1,uVar2);
switchD_1068_138e_caseD_7:
  *(int *)((undefined1 *)&DAT_10d8_4a1e + param_3 * 2) =
       *(int *)((undefined1 *)&DAT_10d8_4a1e + param_3 * 2) + param_2;
  return;
}


