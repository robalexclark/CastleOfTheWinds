// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10d0:09b6; signature and types are provisional.
// Calls: [USER::DESTROYWINDOW]
// Callers: [FUN_10c8_0ed2, FUN_1028_127e, FUN_1078_5262]

void __stdcall16far FUN_10d0_09b6(int *param_1)

{
  int *piVar1;
  undefined2 *puVar2;
  undefined2 unaff_CS;
  undefined2 uVar3;
  int local_8;
  
  local_8 = DAT_10d8_4dc2 + -1;
  if (-1 < local_8) {
    puVar2 = (undefined2 *)((int)(undefined2 *)&DAT_10d8_4c75 + local_8 * 0x11);
    do {
      for (piVar1 = (int *)*puVar2; uVar3 = unaff_CS, piVar1 != (int *)0x0;
          piVar1 = (int *)*(undefined2 *)(*piVar1 + 10)) {
        if (piVar1 == param_1) {
          uVar3 = 0x32f0;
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


