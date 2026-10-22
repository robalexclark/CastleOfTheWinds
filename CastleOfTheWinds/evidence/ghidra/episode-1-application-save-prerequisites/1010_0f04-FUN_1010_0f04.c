// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:0f04; signature and types are provisional.
// Calls: [KERNEL::GETMODULEFILENAME, FUN_1010_2296]
// Callers: [entry]

/* WARNING (jumptable): Unable to track spacebase fully for stack */
/* WARNING: Unable to track spacebase fully for stack */

void FUN_1010_0f04(undefined2 param_1)

{
  char *pcVar1;
  char cVar2;
  int iVar3;
  uint uVar4;
  uint uVar5;
  int iVar6;
  undefined2 *puVar7;
  char *pcVar8;
  char *pcVar9;
  int iVar10;
  char *pcVar11;
  undefined2 uVar12;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined2 uVar13;
  undefined4 uVar14;
  undefined2 in_stack_00000000;
  
  DAT_10f8_08e8 = param_1;
  param_1 = 0xf15;
  DAT_10f8_08e6 = in_stack_00000000;
  uVar14 = FUN_1010_2296();
  iVar6 = DAT_10f8_0866;
  DAT_10f8_08dc = (undefined2)((ulong)uVar14 >> 0x10);
  DAT_10f8_08da = (int)uVar14;
  param_1 = DAT_10f8_08dc;
  iVar3 = GETMODULEFILENAME(unaff_CS,0x104,uVar14);
  *(undefined1 *)(iVar6 + iVar3) = 0;
  iVar6 = 1;
  iVar3 = 1;
  pcVar8 = (char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x71;
LAB_1010_0f42:
  do {
    do {
      pcVar1 = pcVar8;
      pcVar8 = pcVar8 + 1;
      cVar2 = *pcVar1;
    } while (cVar2 == ' ');
  } while (cVar2 == '\t');
  if ((cVar2 != '\r') && (cVar2 != '\0')) {
    iVar3 = iVar3 + 1;
    do {
      pcVar8 = pcVar8 + -1;
LAB_1010_0f55:
      pcVar1 = pcVar8;
      pcVar8 = pcVar8 + 1;
      cVar2 = *pcVar1;
      if ((cVar2 == ' ') || (cVar2 == '\t')) goto LAB_1010_0f42;
      if ((cVar2 == '\r') || (cVar2 == '\0')) break;
      if (cVar2 == '\"') {
LAB_1010_0f8e:
        do {
          while( true ) {
            while( true ) {
              pcVar1 = pcVar8;
              pcVar8 = pcVar8 + 1;
              cVar2 = *pcVar1;
              if ((cVar2 == '\r') || (cVar2 == '\0')) goto LAB_1010_0fbe;
              if (cVar2 == '\"') goto LAB_1010_0f55;
              if (cVar2 == '\\') break;
              iVar6 = iVar6 + 1;
            }
            uVar4 = 0;
            do {
              pcVar11 = pcVar8;
              uVar4 = uVar4 + 1;
              pcVar8 = pcVar11 + 1;
            } while (*pcVar11 == '\\');
            if (*pcVar11 == '\"') break;
            iVar6 = iVar6 + uVar4;
            pcVar8 = pcVar11;
          }
          iVar6 = iVar6 + (uVar4 >> 1) + (uint)((uVar4 & 1) != 0);
        } while ((uVar4 & 1) != 0);
        goto LAB_1010_0f55;
      }
      if (cVar2 != '\\') {
        iVar6 = iVar6 + 1;
        goto LAB_1010_0f55;
      }
      uVar4 = 0;
      do {
        uVar4 = uVar4 + 1;
        pcVar1 = pcVar8;
        pcVar8 = pcVar8 + 1;
      } while (*pcVar1 == '\\');
      if (*pcVar1 == '\"') {
        iVar6 = iVar6 + (uVar4 >> 1) + (uint)((uVar4 & 1) != 0);
        if ((uVar4 & 1) == 0) goto LAB_1010_0f8e;
        goto LAB_1010_0f55;
      }
      iVar6 = iVar6 + uVar4;
    } while( true );
  }
LAB_1010_0fbe:
  *(int *)&DAT_10f8_08d4 = iVar3;
  iVar10 = (iVar3 + 1) * 2;
  iVar6 = -(iVar6 + iVar3 + iVar10 + 1U & 0xfffe);
  *(int *)0x8d6 = (int)&param_1 + iVar6;
  pcVar11 = (char *)((int)&param_1 + iVar10 + iVar6);
  *(undefined2 *)(&stack0x0000 + iVar6) = unaff_SS;
  uVar12 = *(undefined2 *)(&stack0x0000 + iVar6);
  *(undefined2 *)((int)&param_1 + iVar6) = (int)*(undefined4 *)&DAT_10f8_08da;
  puVar7 = (undefined2 *)(&stack0x0004 + iVar6);
  uVar13 = *(undefined2 *)&DAT_10f8_089c;
  pcVar8 = (char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10f8_0010 + 0x71;
LAB_1010_0ff2:
  do {
    do {
      pcVar1 = pcVar8;
      pcVar8 = pcVar8 + 1;
      cVar2 = *pcVar1;
    } while (cVar2 == ' ');
  } while (cVar2 == '\t');
  if ((cVar2 == '\r') || (cVar2 == '\0')) {
LAB_1010_107b:
    *(undefined2 *)(&stack0x0000 + iVar6) = unaff_SS;
    uVar13 = *(undefined2 *)(&stack0x0000 + iVar6);
    *puVar7 = 0;
                    /* WARNING: Could not recover jumptable at 0x10101081. Too many branches */
                    /* WARNING: Treating indirect jump as call */
    (*(code *)(ulong)*(uint *)&DAT_10f8_08e6)();
    return;
  }
  *puVar7 = pcVar11;
  puVar7 = puVar7 + 1;
  do {
    pcVar8 = pcVar8 + -1;
LAB_1010_1009:
    pcVar1 = pcVar8;
    pcVar8 = pcVar8 + 1;
    cVar2 = *pcVar1;
    if ((cVar2 == ' ') || (cVar2 == '\t')) {
      pcVar1 = pcVar11;
      pcVar11 = pcVar11 + 1;
      *pcVar1 = '\0';
      goto LAB_1010_0ff2;
    }
    if ((cVar2 == '\r') || (cVar2 == '\0')) {
LAB_1010_1078:
      *pcVar11 = '\0';
      goto LAB_1010_107b;
    }
    pcVar9 = pcVar8;
    if (cVar2 == '\"') {
LAB_1010_1045:
      while( true ) {
        pcVar8 = pcVar9 + 1;
        cVar2 = *pcVar9;
        if ((cVar2 == '\r') || (cVar2 == '\0')) goto LAB_1010_1078;
        if (cVar2 == '\"') break;
        if (cVar2 == '\\') {
          uVar4 = 0;
          do {
            pcVar9 = pcVar8;
            uVar4 = uVar4 + 1;
            pcVar8 = pcVar9 + 1;
          } while (*pcVar9 == '\\');
          if (*pcVar9 == '\"') {
            for (uVar5 = uVar4 >> 1; uVar5 != 0; uVar5 = uVar5 - 1) {
              pcVar1 = pcVar11;
              pcVar11 = pcVar11 + 1;
              *pcVar1 = '\\';
            }
            if ((uVar4 & 1) == 0) break;
            pcVar1 = pcVar11;
            pcVar11 = pcVar11 + 1;
            *pcVar1 = '\"';
            pcVar9 = pcVar8;
          }
          else {
            for (; uVar4 != 0; uVar4 = uVar4 - 1) {
              pcVar1 = pcVar11;
              pcVar11 = pcVar11 + 1;
              *pcVar1 = '\\';
            }
          }
        }
        else {
          pcVar1 = pcVar11;
          pcVar11 = pcVar11 + 1;
          *pcVar1 = cVar2;
          pcVar9 = pcVar8;
        }
      }
      goto LAB_1010_1009;
    }
    if (cVar2 != '\\') {
      pcVar1 = pcVar11;
      pcVar11 = pcVar11 + 1;
      *pcVar1 = cVar2;
      goto LAB_1010_1009;
    }
    uVar4 = 0;
    do {
      uVar4 = uVar4 + 1;
      pcVar1 = pcVar8;
      pcVar8 = pcVar8 + 1;
    } while (*pcVar1 == '\\');
    if (*pcVar1 == '\"') {
      for (uVar5 = uVar4 >> 1; uVar5 != 0; uVar5 = uVar5 - 1) {
        pcVar1 = pcVar11;
        pcVar11 = pcVar11 + 1;
        *pcVar1 = '\\';
      }
      pcVar9 = pcVar8;
      if ((uVar4 & 1) == 0) goto LAB_1010_1045;
      pcVar1 = pcVar11;
      pcVar11 = pcVar11 + 1;
      *pcVar1 = '\"';
      goto LAB_1010_1009;
    }
    for (; uVar4 != 0; uVar4 = uVar4 - 1) {
      pcVar1 = pcVar11;
      pcVar11 = pcVar11 + 1;
      *pcVar1 = '\\';
    }
  } while( true );
}


