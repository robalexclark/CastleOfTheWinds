// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1098:133a; signature and types are provisional.
// Calls: [FUN_1058_04f4, FUN_10a0_14ce, FUN_1098_12a6]
// Callers: [FUN_1050_0714, FUN_1050_1dbc, FUN_1058_0bb0]

void __cdecl16far FUN_1098_133a(void)

{
  int iVar1;
  int unaff_BP;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  do {
    iVar1 = FUN_1058_04f4(1,&local_8,&local_6);
    if (iVar1 == 0) {
      return;
    }
    iVar1 = FUN_10a0_14ce(local_8,local_6,DAT_10f8_4d1d,DAT_10f8_4d1c);
  } while (iVar1 != 0);
  FUN_1098_12a6(0,0xffff,0xffff,local_8,local_6);
  return;
}


