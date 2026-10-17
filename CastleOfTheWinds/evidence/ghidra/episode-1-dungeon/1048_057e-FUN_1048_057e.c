// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1048:057e; signature and types are provisional.
// Calls: [USER::SETRECT, USER::INVALIDATERECT]
// Callers: [FUN_1058_0bb0, FUN_1080_118e, FUN_1090_268a, FUN_1058_1398, FUN_1038_0f62, FUN_1038_10ce, FUN_1080_15a0, FUN_1080_070a, FUN_1050_0494, FUN_1068_1ce4, FUN_1088_0b70, FUN_10a8_00e4, FUN_1058_155c, FUN_1090_224c]

void __stdcall16far FUN_1048_057e(int param_1)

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
  uStack_4 = 0x10f8;
  if (DAT_10f8_4bea != 0) {
    if (param_1 == -1) {
      puVar1 = (undefined1 *)0x0;
      uVar3 = unaff_CS;
      unaff_SS = in_stack_0000ffea;
      iVar2 = 0;
    }
    else {
      if (*(byte *)(param_1 + 0x36e) == 0xfe) {
        return;
      }
      iVar2 = ((uint)*(byte *)(param_1 + 0x36e) - DAT_10f8_4152) * DAT_10f8_4134;
      uVar3 = 0x2cf0;
      SETRECT(unaff_CS,DAT_10f8_4134 + iVar2,DAT_10f8_4128,iVar2,0,local_c);
      puVar1 = local_c;
      iVar2 = DAT_10f8_4bea;
    }
    INVALIDATERECT(uVar3,1,puVar1,unaff_SS,iVar2);
  }
  return;
}


