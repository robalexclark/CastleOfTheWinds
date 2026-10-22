// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1bae; signature and types are provisional.
// Calls: [FUN_1068_0066, FUN_1068_06d4, FUN_1028_08fa, FUN_1058_1bae, FUN_1028_04c4]
// Callers: [FUN_1058_1b00, FUN_1058_1bae]

undefined2 __stdcall16far
FUN_1058_1bae(int param_1,undefined2 param_2,undefined2 param_3,int *param_4)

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
          FUN_1068_06d4(0xffff,param_4,uVar3);
          FUN_1068_0066(uVar3);
          FUN_1028_04c4();
          if (DAT_10f8_4eb6 == '\x02') {
            FUN_1028_08fa();
          }
        }
        return 1;
      }
      if (((*(byte *)(iVar4 + 9) & 0x80) != 0) &&
         (iVar4 = FUN_1058_1bae(param_1,param_2,param_3,*(undefined2 *)(uVar5 + 3)), iVar4 != 0)) {
        return 1;
      }
    }
    uVar5 = uVar5 + 5;
  } while( true );
}


