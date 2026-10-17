// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1070:2a9c; signature and types are provisional.
// Calls: [FUN_1010_0b0a, FUN_1068_1956, FUN_1010_0bb8]
// Callers: [FUN_1028_0f00, FUN_1020_0ed0]

void __stdcall16far FUN_1070_2a9c(char *param_1)

{
  char cVar1;
  int iVar2;
  undefined4 uVar3;
  undefined2 uVar4;
  undefined2 uVar5;
  
  if (((param_1[9] & 1U) == 0) && (iVar2 = FUN_1068_1956(0,param_1), iVar2 == 0)) {
    cVar1 = *param_1;
    if (cVar1 == '\x06') {
      uVar5 = 0;
      uVar4 = 5;
      uVar3 = CONCAT22(*(undefined2 *)((uint)(byte)param_1[1] * 10 + 0x24de),
                       *(undefined2 *)((uint)(byte)param_1[1] * 10 + 0x24dc));
    }
    else if (cVar1 == '\a') {
      uVar5 = 0;
      uVar4 = 5;
      uVar3 = CONCAT22(*(undefined2 *)((uint)(byte)param_1[1] * 6 + 0x428),
                       *(undefined2 *)((uint)(byte)param_1[1] * 6 + 0x426));
    }
    else if (cVar1 == '\b') {
      uVar5 = 0;
      uVar4 = 5;
      uVar3 = CONCAT22(*(undefined2 *)((uint)(byte)param_1[1] * 6 + 0x1d52),
                       *(undefined2 *)((uint)(byte)param_1[1] * 6 + 0x1d50));
    }
    else {
      if (cVar1 != '\t') {
        return;
      }
      uVar5 = 0;
      uVar4 = 5;
      uVar3 = CONCAT22(*(undefined2 *)((uint)(byte)param_1[1] * 8 + 0x1292),
                       *(undefined2 *)((uint)(byte)param_1[1] * 8 + 0x1290));
    }
  }
  else {
    uVar5 = 0;
    uVar4 = 100;
    uVar3 = FUN_1010_0b0a(-(DAT_10f8_00b0 * DAT_10f8_4c60 + -0x3c),0,*(undefined2 *)(param_1 + 2),
                          *(undefined2 *)(param_1 + 4));
  }
  FUN_1010_0bb8(uVar3,uVar4,uVar5);
  return;
}


