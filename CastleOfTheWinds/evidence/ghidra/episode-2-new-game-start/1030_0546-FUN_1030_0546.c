// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1030:0546; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, USER::SETRECT]
// Callers: [FUN_1090_00e4, FUN_1070_0c64, FUN_1040_0bb6, FUN_1068_070a, FUN_1068_1094, FUN_1050_1cfc, FUN_1068_14a6, FUN_1040_155a, FUN_1078_484a, FUN_1040_1396, FUN_1020_10ce, FUN_1020_0f62, FUN_1038_07d4, FUN_1078_440c]

void __stdcall16far FUN_1030_0546(int param_1)

{
  undefined1 *puVar1;
  int iVar2;
  int unaff_BP;
  undefined2 unaff_CS;
  undefined2 uVar3;
  undefined2 unaff_SS;
  undefined2 in_stack_0000ffea;
  undefined1 local_c [8];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  if (DAT_10d8_4cf0 != 0) {
    if (param_1 == -1) {
      puVar1 = (undefined1 *)0x0;
      uVar3 = unaff_CS;
      unaff_SS = in_stack_0000ffea;
      iVar2 = 0;
    }
    else {
      if (*(byte *)(param_1 + 0x27c) == 0xfe) {
        return;
      }
      iVar2 = ((uint)*(byte *)(param_1 + 0x27c) - DAT_10d8_4258) * DAT_10d8_423a;
      uVar3 = 0x32f0;
      SETRECT(unaff_CS,DAT_10d8_423a + iVar2,DAT_10d8_422e,iVar2,0,local_c);
      puVar1 = local_c;
      iVar2 = DAT_10d8_4cf0;
    }
    INVALIDATERECT(uVar3,1,puVar1,unaff_SS,iVar2);
  }
  return;
}


