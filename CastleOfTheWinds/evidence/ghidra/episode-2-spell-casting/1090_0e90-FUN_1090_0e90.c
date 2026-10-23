// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:0e90; signature and types are provisional.
// Calls: [FUN_1090_228a, FUN_1068_1094, FUN_1068_0000, FUN_1030_0298]
// Callers: [FUN_1090_01e0]

void __stdcall16far FUN_1090_0e90(int param_1)

{
  int *piVar1;
  int *piVar2;
  int iVar3;
  
  iVar3 = 0;
  if (((DAT_10d8_4f1e != 0) && (DAT_10d8_4f20 == 3)) && (DAT_10d8_4f22 == -6)) {
    iVar3 = 1;
  }
  if (DAT_10d8_4dec != (int *)0x0) {
    piVar1 = (int *)*DAT_10d8_4dec;
    for (piVar2 = piVar1 + 2; piVar2 < piVar1 + *piVar1 * 5 + 2; piVar2 = piVar2 + 5) {
      if ((piVar2[1] == 3) && (piVar2[2] == -6)) {
        iVar3 = iVar3 + 1;
      }
    }
  }
  if (iVar3 < 5) {
    FUN_1090_228a(DAT_10d8_4e23,DAT_10d8_4e22);
    FUN_1068_1094(0,0,6,3);
    iVar3 = DAT_10d8_4e0a;
    if (param_1 == 0) {
      iVar3 = 0;
    }
    FUN_1068_0000(0,0,0xfffa,3,iVar3 + 10,(undefined2 *)&DAT_10d8_4dec,(undefined2 *)&DAT_10d8_4f1e)
    ;
  }
  else {
    FUN_1030_0298(1,0x13c);
  }
  return;
}


