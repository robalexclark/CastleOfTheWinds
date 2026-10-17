// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1b00; signature and types are provisional.
// Calls: [FUN_1028_04c4, FUN_1058_1bae, FUN_1028_08fa, FUN_1068_06d4, FUN_1068_0066]
// Callers: [FUN_1050_0714, FUN_1080_070a, FUN_10b0_0ba6]

undefined2 __stdcall16far FUN_1058_1b00(int param_1,undefined2 param_2,undefined2 param_3)

{
  int iVar1;
  undefined2 uVar2;
  int iVar3;
  uint uVar4;
  
  iVar1 = *DAT_10f8_4dea;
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
          FUN_1068_06d4(0xffff,DAT_10f8_4dea,uVar2);
          FUN_1068_0066(uVar2);
          FUN_1028_04c4();
          if (DAT_10f8_4eb6 == '\x02') {
            FUN_1028_08fa();
          }
        }
        return 1;
      }
      if (((*(byte *)(iVar3 + 9) & 0x80) != 0) &&
         (iVar3 = FUN_1058_1bae(param_1,param_2,param_3,*(undefined2 *)(uVar4 + 3)), iVar3 != 0)) {
        return 1;
      }
    }
    uVar4 = uVar4 + 5;
  } while( true );
}


