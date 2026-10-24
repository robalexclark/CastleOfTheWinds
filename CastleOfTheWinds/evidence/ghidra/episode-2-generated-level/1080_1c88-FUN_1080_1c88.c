// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1080:1c88; signature and types are provisional.
// Calls: [KERNEL::LOCALREALLOC, FUN_1040_1f56]
// Callers: [FUN_1098_2876, FUN_1038_2012, FUN_1080_1d06, FUN_1098_1ffc, FUN_1090_3242, FUN_1038_07d4]

void __stdcall16far FUN_1080_1c88(int param_1)

{
  int *piVar1;
  undefined2 unaff_CS;
  
  if (DAT_10d8_4fd2 == (int *)0x0) {
    unaff_CS = 0x1040;
    DAT_10d8_4fd2 = (int *)FUN_1040_1f56(6,0x42);
    piVar1 = (int *)*DAT_10d8_4fd2;
    *(undefined2 *)(*DAT_10d8_4fd2 + 2) = 1;
    *piVar1 = 0;
  }
  else {
    piVar1 = (int *)*DAT_10d8_4fd2;
  }
  if (piVar1[1] == *piVar1) {
    DAT_10d8_4fd2 = (int *)LOCALREALLOC(unaff_CS,0x42,(*piVar1 + 4) * 2);
    if (DAT_10d8_4fd2 == (int *)0x0) {
      return;
    }
    piVar1 = (int *)*DAT_10d8_4fd2;
    *(int *)(*DAT_10d8_4fd2 + 2) = *(int *)(*DAT_10d8_4fd2 + 2) + 2;
  }
  piVar1[*piVar1 + 2] = param_1;
  *piVar1 = *piVar1 + 1;
  return;
}


