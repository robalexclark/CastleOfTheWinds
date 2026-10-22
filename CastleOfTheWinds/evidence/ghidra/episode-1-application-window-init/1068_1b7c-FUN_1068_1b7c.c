// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:1b7c; signature and types are provisional.
// Calls: [USER::INVALIDATERECT, FUN_1068_1bd8]
// Callers: [WNDPROC]

void __cdecl16far FUN_1068_1b7c(void)

{
  int iVar1;
  int *piVar2;
  int iVar3;
  undefined2 unaff_CS;
  undefined2 uVar4;
  
  iVar1 = *(int *)(*DAT_10f8_4dea + 0x6c);
  if (iVar1 != 0) {
    FUN_1068_1bd8(iVar1);
    iVar3 = 0;
    if (0 < DAT_10f8_4cbc) {
      piVar2 = (int *)&DAT_10f8_4b6f;
      do {
        uVar4 = unaff_CS;
        if (iVar1 == *piVar2) {
          uVar4 = 0x2cf0;
          INVALIDATERECT(unaff_CS,1,0,0,*(undefined2 *)((int)piVar2 + -0xf));
        }
        piVar2 = (int *)((int)piVar2 + 0x11);
        iVar3 = iVar3 + 1;
        unaff_CS = uVar4;
      } while (iVar3 < DAT_10f8_4cbc);
    }
  }
  return;
}


