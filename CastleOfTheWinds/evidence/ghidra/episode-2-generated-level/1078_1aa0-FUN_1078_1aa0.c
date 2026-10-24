// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:1aa0; signature and types are provisional.
// Calls: [FUN_1078_5578, FUN_1070_1bbe, FUN_1048_4fd4, FUN_1078_5488, FUN_1030_00ca, FUN_1078_1142]
// Callers: [FUN_1078_0ed4]

void __stdcall16far
FUN_1078_1aa0(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  char cVar1;
  char *pcVar2;
  undefined2 uVar3;
  int unaff_BP;
  undefined2 uVar4;
  undefined1 *puVar5;
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (param_4 == 2) {
    if (*(char *)*param_5 != '\x10') {
      puVar5 = local_54;
      uVar4 = 0x73;
      uVar3 = FUN_1078_5578(0,*(undefined1 *)(*param_5 + 1));
      uVar3 = FUN_1048_4fd4(0,0,0,0,uVar3,uVar4,puVar5);
      FUN_1030_00ca(0,uVar3);
      return;
    }
    cVar1 = ((char *)*param_5)[1];
    if (cVar1 == -0x7c) {
      uVar3 = 0xf;
    }
    else if (cVar1 == -0x7b) {
      uVar3 = 0x11;
    }
    else if (cVar1 == -0x7a) {
      uVar3 = 0x13;
    }
    else {
      uVar3 = 0x15;
    }
  }
  else {
    pcVar2 = (char *)*param_5;
    if ((*pcVar2 != '\x10') || (param_4 != 3)) {
      FUN_1078_1142(param_1,param_2,param_3,param_4,param_5);
      return;
    }
    cVar1 = pcVar2[1];
    FUN_1078_5488(pcVar2);
    if (cVar1 == -0x7c) {
      uVar3 = 0xe;
    }
    else if (cVar1 == -0x7b) {
      uVar3 = 0x10;
    }
    else if (cVar1 == -0x7a) {
      uVar3 = 0x12;
    }
    else {
      uVar3 = 0x14;
    }
  }
  FUN_1070_1bbe(1,uVar3,DAT_10d8_4fc6);
  return;
}


