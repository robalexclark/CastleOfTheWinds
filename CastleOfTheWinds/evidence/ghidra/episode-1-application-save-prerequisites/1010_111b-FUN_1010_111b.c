// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:111b; signature and types are provisional.
// Calls: [KERNEL::FATALEXIT, FUN_1010_2259, FUN_1010_2222, KERNEL::FATALAPPEXIT, FUN_1010_0ee0]
// Callers: [FUN_1010_21c8, FUN_1010_21ee, FUN_1010_2296, FUN_1010_21c1, entry]

undefined2 FUN_1010_111b(void)

{
  char *pcVar1;
  undefined2 in_AX;
  char *pcVar2;
  int iVar3;
  char extraout_DH;
  int unaff_BP;
  int unaff_SI;
  char *pcVar4;
  undefined2 unaff_CS;
  undefined2 unaff_SS;
  undefined2 uVar5;
  
  uVar5 = in_AX;
  FUN_1010_0ee0();
  FUN_1010_2259(in_AX);
  pcVar2 = (char *)FUN_1010_2222(uVar5);
  if (pcVar2 != (char *)0x0) {
    iVar3 = 9;
    if (*pcVar2 == 'M') {
      iVar3 = 0xf;
    }
    pcVar2 = pcVar2 + iVar3;
    iVar3 = 0x22;
    pcVar4 = pcVar2;
    do {
      if (iVar3 == 0) break;
      iVar3 = iVar3 + -1;
      pcVar1 = pcVar4;
      pcVar4 = pcVar4 + 1;
    } while (*pcVar1 != '\r');
    pcVar4[-1] = '\0';
  }
  uVar5 = 0;
  FATALAPPEXIT(unaff_CS,pcVar2,0x10f8);
  FATALEXIT(0x2cf0,0xff,uVar5);
  pcVar1 = (char *)(unaff_BP + unaff_SI + 0x1f);
  *pcVar1 = *pcVar1 + extraout_DH;
  return 0;
}


