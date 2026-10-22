// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:05b8; signature and types are provisional.
// Calls: []
// Callers: [FUN_1030_030c, CHURCHDLGPROC]

undefined2 __stdcall16far FUN_1068_05b8(int param_1,int *param_2)

{
  int *piVar1;
  int *piVar2;
  
  if (param_2 != (int *)0x0) {
    piVar1 = (int *)*param_2;
    for (piVar2 = piVar1 + 2; piVar1 + *piVar1 * 5 + 2 != piVar2; piVar2 = piVar2 + 5) {
      if (piVar2[1] == param_1) {
        return 1;
      }
    }
  }
  return 0;
}


