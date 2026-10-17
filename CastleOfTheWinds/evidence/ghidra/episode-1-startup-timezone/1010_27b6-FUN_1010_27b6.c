// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:27b6; signature and types are provisional.
// Calls: [FUN_1010_2ad4, thunk_FUN_1010_1fc8, FUN_1010_2aac, FUN_1010_0b0a]
// Callers: [FUN_1010_279a]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

void __cdecl16far FUN_1010_27b6(void)

{
  char cVar1;
  long lVar2;
  char *pcVar3;
  undefined2 uVar4;
  uint uVar5;
  undefined2 uVar6;
  int iVar7;
  char *pcVar8;
  long lVar9;
  long lVar10;
  undefined2 uVar11;
  undefined2 uVar12;
  
  pcVar3 = (char *)FUN_1010_2ad4(0x9c8);
  if ((pcVar3 != (char *)0x0) && (*pcVar3 != '\0')) {
    FUN_1010_2aac(DAT_10f8_09d2,pcVar3,3);
    pcVar8 = pcVar3 + 3;
    cVar1 = *pcVar8;
    if (cVar1 == '-') {
      pcVar8 = pcVar3 + 4;
    }
    uVar6 = 0;
    uVar12 = 0;
    uVar11 = 0xe10;
    uVar4 = thunk_FUN_1010_1fc8(pcVar8,0xe10,0);
    lVar9 = FUN_1010_0b0a(uVar4,uVar6,uVar11,uVar12);
    DAT_10f8_09ce = (int)((ulong)lVar9 >> 0x10);
    DAT_10f8_09cc = (uint)lVar9;
    for (; (*pcVar8 == '+' || (('/' < *pcVar8 && (*pcVar8 < ':')))); pcVar8 = pcVar8 + 1) {
    }
    if (*pcVar8 == ':') {
      uVar6 = 0;
      uVar12 = 0;
      uVar11 = 0x3c;
      pcVar8 = pcVar8 + 1;
      uVar4 = thunk_FUN_1010_1fc8(pcVar8,0x3c,0);
      lVar10 = FUN_1010_0b0a(uVar4,uVar6,uVar11,uVar12);
      lVar9 = CONCAT22(DAT_10f8_09ce,DAT_10f8_09cc);
      iVar7 = (int)((ulong)lVar10 >> 0x10);
      lVar2 = lVar10 + lVar9;
      DAT_10f8_09cc = (uint)lVar2;
      DAT_10f8_09ce = (int)((ulong)lVar2 >> 0x10);
      for (; ('/' < *pcVar8 && (*pcVar8 < ':')); pcVar8 = pcVar8 + 1) {
      }
      lVar9 = lVar10 + lVar9;
      if (*pcVar8 == ':') {
        pcVar8 = pcVar8 + 1;
        uVar5 = thunk_FUN_1010_1fc8(pcVar8);
        iVar7 = DAT_10f8_09ce + iVar7 + (uint)CARRY2(DAT_10f8_09cc,uVar5);
        for (; (lVar9 = CONCAT22(iVar7,DAT_10f8_09cc + uVar5), '/' < *pcVar8 &&
               (lVar9 = CONCAT22(iVar7,DAT_10f8_09cc + uVar5), *pcVar8 < ':')); pcVar8 = pcVar8 + 1)
        {
        }
      }
    }
    DAT_10f8_09ce = (int)((ulong)lVar9 >> 0x10);
    DAT_10f8_09cc = (uint)lVar9;
    if (cVar1 == '-') {
      lVar9 = CONCAT22(-(DAT_10f8_09ce + (uint)(DAT_10f8_09cc != 0)),-DAT_10f8_09cc);
    }
    DAT_10f8_09ce = (int)((ulong)lVar9 >> 0x10);
    DAT_10f8_09cc = (uint)lVar9;
    DAT_10f8_09d0 = (int)*pcVar8;
    if (DAT_10f8_09d0 == 0) {
      *_DAT_10f8_09d4 = 0;
    }
    else {
      FUN_1010_2aac(_DAT_10f8_09d4,pcVar8,3);
    }
  }
  return;
}


