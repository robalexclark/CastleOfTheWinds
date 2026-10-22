// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:5210; signature and types are provisional.
// Calls: [FUN_1078_50d6]
// Callers: [FUN_1088_08fa]

undefined2 __stdcall16far FUN_1078_5210(int param_1)

{
  int iVar1;
  undefined2 uVar2;
  
  iVar1 = FUN_1078_50d6(0,0x8000,param_1);
  if ((iVar1 == 0) && ((*(byte *)(param_1 + 10) & 1) != 0)) {
    if (*(char *)(param_1 + 0x15) == -1) {
      if (*(byte *)(param_1 + 0x17) < DAT_10d8_4e23) goto LAB_1078_5254;
    }
    else if (*(byte *)(param_1 + 0x15) < 4) {
      return 0;
    }
    uVar2 = 1;
  }
  else {
LAB_1078_5254:
    uVar2 = 0;
  }
  return uVar2;
}


