// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1080:1d9a; signature and types are provisional.
// Calls: [FUN_1040_04fa, FUN_1080_1d06, FUN_1088_1504]
// Callers: [FUN_1038_0a22, FUN_1038_1edc, FUN_1040_0bb6]

void __cdecl16far FUN_1080_1d9a(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  do {
    iVar1 = FUN_1040_04fa(1,&local_8,&local_6);
    if (iVar1 == 0) {
      return;
    }
    iVar1 = FUN_1088_1504(local_8,local_6,DAT_10d8_4e23,DAT_10d8_4e22);
  } while (iVar1 != 0);
  FUN_1080_1d06(0,0xffff,0xffff,local_8,local_6);
  return;
}


