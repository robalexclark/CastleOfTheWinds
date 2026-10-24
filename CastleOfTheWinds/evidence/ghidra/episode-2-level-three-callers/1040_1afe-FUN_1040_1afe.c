// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1afe; signature and types are provisional.
// Calls: [FUN_1040_1bac, FUN_1050_06d2, FUN_10d0_049e, FUN_1050_0066, FUN_10d0_08d4]
// Callers: [FUN_1068_070a, FUN_1098_0ba6, FUN_1070_0c64]

undefined2 __stdcall16far FUN_1040_1afe(int param_1,undefined2 param_2,undefined2 param_3)

{
  int iVar1;
  undefined2 uVar2;
  int iVar3;
  uint uVar4;
  
  iVar1 = *DAT_10d8_4ef0;
  uVar4 = iVar1 + 0x28;
  do {
    if (iVar1 + 0x73U <= uVar4) {
      return 0;
    }
    if (*(int *)(uVar4 + 3) != 0) {
      iVar3 = *(int *)*(undefined2 *)(uVar4 + 3);
      if ((*(char *)*(int *)*(undefined2 *)(uVar4 + 3) == (char)param_3) &&
         (*(char *)(iVar3 + 1) == (char)param_2)) {
        if (param_1 != 0) {
          uVar2 = *(undefined2 *)(uVar4 + 3);
          FUN_1050_06d2(0xffff,DAT_10d8_4ef0,uVar2);
          FUN_1050_0066(uVar2);
          FUN_10d0_049e();
          if (DAT_10d8_4fce == '\x02') {
            FUN_10d0_08d4();
          }
        }
        return 1;
      }
      if (((*(byte *)(iVar3 + 9) & 0x80) != 0) &&
         (iVar3 = FUN_1040_1bac(param_1,param_2,param_3,*(undefined2 *)(uVar4 + 3)), iVar3 != 0)) {
        return 1;
      }
    }
    uVar4 = uVar4 + 5;
  } while( true );
}


