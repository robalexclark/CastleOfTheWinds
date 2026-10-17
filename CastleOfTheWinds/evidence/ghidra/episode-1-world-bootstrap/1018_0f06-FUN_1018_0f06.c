// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1018:0f06; signature and types are provisional.
// Calls: [USER::DESTROYWINDOW]
// Callers: [FUN_1000_1e96]

void __cdecl16far FUN_1018_0f06(void)

{
  int *piVar1;
  int iVar2;
  int iVar3;
  int *piVar4;
  undefined2 unaff_CS;
  undefined2 uVar5;
  int local_8;
  
  if ((DAT_10f8_4cbc != 0) && (local_8 = DAT_10f8_4cbc + -1, -1 < local_8)) {
    piVar4 = (int *)((int)(undefined2 *)&DAT_10f8_4b6f + local_8 * 0x11);
    do {
      uVar5 = unaff_CS;
      if ((*(byte *)(piVar4 + -2) & 1) == 0) {
        piVar1 = (int *)*piVar4;
        if (piVar1 != (int *)0x0) {
          iVar2 = *piVar1;
          iVar3 = *(int *)(iVar2 + 10);
          while (iVar3 != 0) {
            piVar1 = (int *)*(undefined2 *)(iVar2 + 10);
            iVar2 = *piVar1;
            iVar3 = *(int *)(iVar2 + 10);
          }
          if (piVar1 != DAT_10f8_4dea) {
            uVar5 = 0x2cf0;
            DESTROYWINDOW(unaff_CS,*(undefined2 *)((int)piVar4 + -0xf));
          }
        }
      }
      else {
        *piVar4 = 0;
      }
      piVar4 = (int *)((int)piVar4 + -0x11);
      local_8 = local_8 + -1;
      unaff_CS = uVar5;
    } while (-1 < local_8);
  }
  return;
}


