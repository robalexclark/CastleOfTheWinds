// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1bac; signature and types are provisional.
// Calls: [FUN_10d0_08d4, FUN_1050_06d2, FUN_1040_1bac, FUN_10d0_049e, FUN_1050_0066]
// Callers: [FUN_1040_1bac, FUN_1040_1afe]

undefined2 __stdcall16far
FUN_1040_1bac(int param_1,undefined2 param_2,undefined2 param_3,int *param_4)

{
  int iVar1;
  int iVar2;
  undefined2 uVar3;
  int iVar4;
  uint uVar5;
  
  iVar1 = *param_4;
  iVar2 = *(int *)(iVar1 + 0x24);
  uVar5 = *param_4 + 0x28;
  do {
    if (iVar1 + iVar2 * 5 + 0x28U <= uVar5) {
      return 0;
    }
    if (*(int *)(uVar5 + 3) != 0) {
      iVar4 = *(int *)*(undefined2 *)(uVar5 + 3);
      if ((*(char *)*(int *)*(undefined2 *)(uVar5 + 3) == (char)param_3) &&
         (*(char *)(iVar4 + 1) == (char)param_2)) {
        if (param_1 != 0) {
          uVar3 = *(undefined2 *)(uVar5 + 3);
          FUN_1050_06d2(0xffff,param_4,uVar3);
          FUN_1050_0066(uVar3);
          FUN_10d0_049e();
          if (DAT_10d8_4fce == '\x02') {
            FUN_10d0_08d4();
          }
        }
        return 1;
      }
      if (((*(byte *)(iVar4 + 9) & 0x80) != 0) &&
         (iVar4 = FUN_1040_1bac(param_1,param_2,param_3,*(undefined2 *)(uVar5 + 3)), iVar4 != 0)) {
        return 1;
      }
    }
    uVar5 = uVar5 + 5;
  } while( true );
}


