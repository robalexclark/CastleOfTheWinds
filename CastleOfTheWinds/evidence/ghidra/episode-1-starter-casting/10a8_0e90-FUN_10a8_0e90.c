// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:0e90; signature and types are provisional.
// Calls: [FUN_10a8_228a, FUN_1048_0298, FUN_1080_0000, FUN_1080_118e]
// Callers: [FUN_10a8_01e0]

void __stdcall16far FUN_10a8_0e90(int param_1)

{
  int *piVar1;
  int *piVar2;
  int iVar3;
  
  iVar3 = 0;
  if (((DAT_10f8_4e1e != 0) && (DAT_10f8_4e20 == 3)) && (DAT_10f8_4e22 == -6)) {
    iVar3 = 1;
  }
  if (DAT_10f8_4ce6 != (int *)0x0) {
    piVar1 = (int *)*DAT_10f8_4ce6;
    for (piVar2 = piVar1 + 2; piVar2 < piVar1 + *piVar1 * 5 + 2; piVar2 = piVar2 + 5) {
      if ((piVar2[1] == 3) && (piVar2[2] == -6)) {
        iVar3 = iVar3 + 1;
      }
    }
  }
  if (iVar3 < 5) {
    FUN_10a8_228a(DAT_10f8_4d1d,DAT_10f8_4d1c);
    FUN_1080_118e(0,0,6,3);
    iVar3 = DAT_10f8_4d04;
    if (param_1 == 0) {
      iVar3 = 0;
    }
    FUN_1080_0000(0,0,0xfffa,3,iVar3 + 10,(undefined2 *)&DAT_10f8_4ce6,(undefined2 *)&DAT_10f8_4e1e)
    ;
  }
  else {
    FUN_1048_0298(1,0x13c);
  }
  return;
}


