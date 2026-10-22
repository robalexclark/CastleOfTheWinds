// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1028:0692; signature and types are provisional.
// Calls: [FUN_1028_073e, USER::ENABLEMENUITEM]
// Callers: [WNDPROC]

void __stdcall16far FUN_1028_0692(void)

{
  int iVar1;
  int iVar2;
  char *pcVar3;
  int *piVar4;
  undefined2 unaff_CS;
  undefined2 uVar5;
  char *local_8;
  int local_6;
  
  local_6 = 0;
  if (DAT_10f8_4dea != (int *)0x0) {
    iVar2 = *DAT_10f8_4dea;
    local_8 = (char *)(iVar2 + 0x73);
    pcVar3 = (char *)(iVar2 + 0x28);
    piVar4 = (int *)*(undefined2 *)(iVar2 + 0x3f);
    while( true ) {
      for (; pcVar3 < local_8; pcVar3 = pcVar3 + 5) {
        uVar5 = unaff_CS;
        if ((*(int *)(pcVar3 + 3) != 0) &&
           ((iVar2 = **(int **)(pcVar3 + 3), (*(byte *)(**(int **)(pcVar3 + 3) + 8) & 4) != 0 ||
            ((*(byte *)(iVar2 + 9) & 1) == 0)))) {
          iVar1 = local_6 + 0x77;
          iVar2 = FUN_1028_073e(iVar2);
          uVar5 = 0x2cf0;
          ENABLEMENUITEM(unaff_CS,iVar2 != 0,iVar1);
          local_6 = local_6 + 1;
        }
        unaff_CS = uVar5;
      }
      if ((piVar4 == (int *)0x0) || (local_8 = (char *)*piVar4, *local_8 != '\x0f')) break;
      local_8 = local_8 + *(int *)(local_8 + 0x24) * 5 + 0x28;
      pcVar3 = (char *)(*piVar4 + 0x28);
      piVar4 = (int *)0x0;
    }
  }
  return;
}


