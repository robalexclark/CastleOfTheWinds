// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1b10; signature and types are provisional.
// Calls: [FUN_1050_07c0, FUN_1050_00f0, FUN_1058_20aa, FUN_1050_0000]
// Callers: [FUN_1078_2206, FUN_1008_3168]

int * __cdecl16far FUN_1050_1b10(void)

{
  int *piVar1;
  int iVar2;
  int iVar3;
  int iVar4;
  
  piVar1 = (int *)FUN_1050_07c0(2,0xd,0x10,0);
  if (piVar1 == (int *)0x0) {
LAB_1050_1b39:
    piVar1 = (int *)0x0;
  }
  else {
    iVar4 = 0;
    iVar3 = 0;
    do {
      iVar2 = FUN_1050_0000(1);
      if (iVar2 == 0) {
        FUN_1050_00f0(piVar1);
        goto LAB_1050_1b39;
      }
      FUN_1058_20aa(0,0,iVar3 + 1,iVar2);
      *(int *)(*piVar1 + iVar4 + 0x2b) = iVar2;
      iVar3 = iVar3 + 1;
      iVar4 = iVar4 + 5;
    } while (iVar4 < 0x14);
  }
  return piVar1;
}


