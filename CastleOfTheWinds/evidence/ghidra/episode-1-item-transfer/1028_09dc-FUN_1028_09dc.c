// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1028:09dc; signature and types are provisional.
// Calls: [USER::DESTROYWINDOW]
// Callers: [FUN_1020_0ed0, FUN_1090_2d98, FUN_1040_125a]

void __stdcall16far FUN_1028_09dc(int *param_1)

{
  int *piVar1;
  undefined2 *puVar2;
  undefined2 unaff_CS;
  undefined2 uVar3;
  int local_8;
  
  local_8 = DAT_10f8_4cbc + -1;
  if (-1 < local_8) {
    puVar2 = (undefined2 *)((int)(undefined2 *)&DAT_10f8_4b6f + local_8 * 0x11);
    do {
      for (piVar1 = (int *)*puVar2; uVar3 = unaff_CS, piVar1 != (int *)0x0;
          piVar1 = (int *)*(undefined2 *)(*piVar1 + 10)) {
        if (param_1 == piVar1) {
          uVar3 = 0x2cf0;
          DESTROYWINDOW(unaff_CS,*(undefined2 *)((int)puVar2 + -0xf));
          break;
        }
      }
      puVar2 = (undefined2 *)((int)puVar2 + -0x11);
      local_8 = local_8 + -1;
      unaff_CS = uVar3;
    } while (-1 < local_8);
  }
  return;
}


