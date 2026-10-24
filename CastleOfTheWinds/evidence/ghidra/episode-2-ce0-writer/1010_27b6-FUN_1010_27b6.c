// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:27b6; signature and types are provisional.
// Calls: [thunk_FUN_1010_1fc8, FUN_1010_0b0a, FUN_1010_2aac, FUN_1010_2ad4]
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
  
  pcVar3 = (char *)FUN_1010_2ad4(0x9d4);
  if ((pcVar3 != (char *)0x0) && (*pcVar3 != '\0')) {
    FUN_1010_2aac(_DAT_10d8_09de,pcVar3,3);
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
    DAT_10d8_09da = (int)((ulong)lVar9 >> 0x10);
    DAT_10d8_09d8 = (uint)lVar9;
    for (; (*pcVar8 == '+' || (('/' < *pcVar8 && (*pcVar8 < ':')))); pcVar8 = pcVar8 + 1) {
    }
    if (*pcVar8 == ':') {
      uVar6 = 0;
      uVar12 = 0;
      uVar11 = 0x3c;
      pcVar8 = pcVar8 + 1;
      uVar4 = thunk_FUN_1010_1fc8(pcVar8,0x3c,0);
      lVar10 = FUN_1010_0b0a(uVar4,uVar6,uVar11,uVar12);
      lVar9 = CONCAT22(DAT_10d8_09da,DAT_10d8_09d8);
      iVar7 = (int)((ulong)lVar10 >> 0x10);
      lVar2 = lVar10 + lVar9;
      DAT_10d8_09d8 = (uint)lVar2;
      DAT_10d8_09da = (int)((ulong)lVar2 >> 0x10);
      for (; ('/' < *pcVar8 && (*pcVar8 < ':')); pcVar8 = pcVar8 + 1) {
      }
      lVar9 = lVar10 + lVar9;
      if (*pcVar8 == ':') {
        pcVar8 = pcVar8 + 1;
        uVar5 = thunk_FUN_1010_1fc8(pcVar8);
        iVar7 = DAT_10d8_09da + iVar7 + (uint)CARRY2(DAT_10d8_09d8,uVar5);
        for (; (lVar9 = CONCAT22(iVar7,DAT_10d8_09d8 + uVar5), '/' < *pcVar8 &&
               (lVar9 = CONCAT22(iVar7,DAT_10d8_09d8 + uVar5), *pcVar8 < ':')); pcVar8 = pcVar8 + 1)
        {
        }
      }
    }
    DAT_10d8_09da = (int)((ulong)lVar9 >> 0x10);
    DAT_10d8_09d8 = (uint)lVar9;
    if (cVar1 == '-') {
      lVar9 = CONCAT22(-(DAT_10d8_09da + (uint)(DAT_10d8_09d8 != 0)),-DAT_10d8_09d8);
    }
    DAT_10d8_09da = (int)((ulong)lVar9 >> 0x10);
    DAT_10d8_09d8 = (uint)lVar9;
    DAT_10d8_09dc = (int)*pcVar8;
    if (DAT_10d8_09dc == 0) {
      *(undefined1 *)s___SunMonTueWedThuFriSat_10d8_09df._1_2_ = 0;
    }
    else {
      FUN_1010_2aac(s___SunMonTueWedThuFriSat_10d8_09df._1_2_,pcVar8,3);
    }
  }
  return;
}


