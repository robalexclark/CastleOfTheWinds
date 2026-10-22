// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:1086; signature and types are provisional.
// Calls: [KERNEL::GETDOSENVIRONMENT, FUN_1010_2296]
// Callers: [entry]

void __cdecl16far FUN_1010_1086(void)

{
  int *piVar1;
  char *pcVar2;
  int *piVar3;
  char cVar4;
  undefined2 *puVar5;
  int iVar6;
  int iVar7;
  int iVar8;
  int *piVar9;
  int *piVar10;
  char *pcVar11;
  int *piVar12;
  undefined2 unaff_SS;
  bool bVar13;
  undefined4 uVar14;
  
  uVar14 = GETDOSENVIRONMENT();
  iVar7 = (int)((ulong)uVar14 >> 0x10);
  if ((int)uVar14 != 0) {
    iVar7 = (int)uVar14;
  }
  iVar8 = 0;
  pcVar11 = (char *)0x0;
  iVar6 = -1;
  if (iVar7 != 0) {
    cVar4 = *(char *)0x0;
    while (cVar4 != '\0') {
      do {
        if (iVar6 == 0) break;
        iVar6 = iVar6 + -1;
        pcVar2 = pcVar11;
        pcVar11 = pcVar11 + 1;
      } while (*pcVar2 != '\0');
      iVar8 = iVar8 + 1;
      pcVar2 = pcVar11;
      pcVar11 = pcVar11 + 1;
      cVar4 = *pcVar2;
    }
  }
  pcVar11 = (char *)FUN_1010_2296();
  puVar5 = (undefined2 *)FUN_1010_2296();
  piVar9 = (int *)0x0;
  DAT_10f8_08d8 = puVar5;
  do {
    if (iVar8 == 0) {
      *puVar5 = 0;
      return;
    }
    bVar13 = *piVar9 == *(int *)s__C_FILE_INFO__10f8_087a;
    if (bVar13) {
      piVar12 = (int *)s__C_FILE_INFO__10f8_087a;
      iVar6 = 6;
      piVar10 = piVar9;
      do {
        if (iVar6 == 0) break;
        iVar6 = iVar6 + -1;
        piVar3 = piVar12;
        piVar12 = piVar12 + 1;
        piVar1 = piVar10;
        piVar10 = piVar10 + 1;
        bVar13 = *piVar1 == *piVar3;
      } while (bVar13);
      if (!bVar13) goto LAB_1010_10fb;
    }
    else {
LAB_1010_10fb:
      *puVar5 = pcVar11;
      puVar5 = puVar5 + 1;
    }
    do {
      piVar1 = piVar9;
      piVar9 = (int *)((int)piVar9 + 1);
      iVar6 = *piVar1;
      pcVar2 = pcVar11;
      pcVar11 = pcVar11 + 1;
      *pcVar2 = (char)iVar6;
    } while ((char)iVar6 != '\0');
    iVar8 = iVar8 + -1;
  } while( true );
}


