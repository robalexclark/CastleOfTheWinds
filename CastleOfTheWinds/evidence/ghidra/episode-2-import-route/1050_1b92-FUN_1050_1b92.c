// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:1b92; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, FUN_1050_1bee]
// Callers: [WNDPROC]

void __cdecl16far FUN_1050_1b92(void)

{
  int iVar1;
  int *piVar2;
  int iVar3;
  undefined2 unaff_CS;
  undefined2 uVar4;
  
  iVar1 = *(int *)(*DAT_10d8_4ef0 + 0x6c);
  if (iVar1 != 0) {
    FUN_1050_1bee(iVar1);
    iVar3 = 0;
    if (0 < DAT_10d8_4dc2) {
      piVar2 = (int *)&DAT_10d8_4c75;
      do {
        uVar4 = unaff_CS;
        if (iVar1 == *piVar2) {
          uVar4 = 0x32f0;
          INVALIDATERECT(unaff_CS,1,0,0,*(undefined2 *)((int)piVar2 + -0xf));
        }
        piVar2 = (int *)((int)piVar2 + 0x11);
        iVar3 = iVar3 + 1;
        unaff_CS = uVar4;
      } while (iVar3 < DAT_10d8_4dc2);
    }
  }
  return;
}


