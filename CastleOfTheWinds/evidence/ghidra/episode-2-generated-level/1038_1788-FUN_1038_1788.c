// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:1788; signature and types are provisional.
// Calls: [FUN_1088_2228, FUN_1038_175a, FUN_1088_224e]
// Callers: [FUN_1038_1350]

undefined2 __stdcall16far FUN_1038_1788(uint param_1,undefined2 param_2,undefined2 param_3)

{
  int iVar1;
  int unaff_BP;
  uint uVar2;
  uint uVar3;
  int local_8;
  int local_6 [3];
  
  local_6[2] = unaff_BP + 1;
  local_6[1] = 0x10d8;
  uVar2 = 0;
  do {
    if (param_1 != uVar2) {
      FUN_1038_175a(uVar2,param_2,param_3,&local_8,local_6);
      uVar3 = *(uint *)((local_6[0] * 0x40 + local_8) * 3 + 0xcf2) & 0xff;
      iVar1 = FUN_1088_2228(uVar3);
      if ((iVar1 == 2) && (iVar1 = FUN_1088_224e(uVar3), iVar1 == 0)) {
        return 1;
      }
    }
    uVar2 = uVar2 + 2;
    if (6 < uVar2) {
      return 0;
    }
  } while( true );
}


