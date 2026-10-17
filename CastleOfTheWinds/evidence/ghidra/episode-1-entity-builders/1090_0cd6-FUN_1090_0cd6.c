// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:0cd6; signature and types are provisional.
// Calls: [FUN_1060_4d72, FUN_1088_1aee, FUN_1048_00ca, FUN_1090_2fbe, FUN_1090_0874, FUN_1090_30a4]
// Callers: [FUN_1090_07a4]

void __stdcall16far
FUN_1090_0cd6(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  undefined2 uVar1;
  int unaff_BP;
  undefined2 uVar2;
  undefined1 *puVar3;
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (param_4 == 2) {
    if (*(char *)*param_5 != '\x10') {
      puVar3 = local_54;
      uVar2 = 0x73;
      uVar1 = FUN_1090_30a4(0,*(undefined1 *)(*param_5 + 1));
      uVar1 = FUN_1060_4d72(0,0,0,0,uVar1,uVar2,puVar3);
      FUN_1048_00ca(0,uVar1);
      return;
    }
    uVar1 = 10;
  }
  else {
    if ((*(char *)*param_5 != '\x10') || (param_4 != 3)) {
      FUN_1090_0874(param_1,param_2,param_3,param_4,param_5);
      return;
    }
    FUN_1090_2fbe((char *)*param_5);
    if (DAT_10f8_4d35 != '\0') {
      return;
    }
    uVar1 = 7;
  }
  FUN_1088_1aee(2,uVar1,DAT_10f8_4eae);
  return;
}


