// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:042e; signature and types are provisional.
// Calls: [FUN_1010_1b0a]
// Callers: [FUN_1098_25c2, FUN_1098_2d26, FUN_1098_2c68, FUN_1098_2876]

/* WARNING: Type propagation algorithm not settling */

int __cdecl16far FUN_1010_042e(int param_1,byte *param_2)

{
  byte bVar1;
  bool bVar2;
  bool bVar3;
  bool bVar4;
  int iVar5;
  byte *pbVar6;
  
  if (((param_1 < 0) || (DAT_10d8_08b6 <= param_1)) || (iVar5 = FUN_1010_1b0a(), iVar5 == 0)) {
    return 0;
  }
  pbVar6 = (byte *)(iVar5 + 0xa0);
  bVar1 = *param_2;
  if (bVar1 != 0x77) {
    if (0x77 < bVar1) {
      return 0;
    }
    if (bVar1 != 0x61) {
      if (bVar1 != 0x72) {
        return 0;
      }
      *(undefined1 *)(iVar5 + 6) = 1;
      goto LAB_1010_047e;
    }
  }
  *(undefined1 *)(iVar5 + 6) = 2;
LAB_1010_047e:
  bVar2 = true;
  bVar4 = false;
  bVar3 = false;
  *pbVar6 = DAT_10d8_0970;
LAB_1010_0493:
  param_2 = param_2 + 1;
  if ((*param_2 == 0) || (!bVar2)) {
    DAT_10d8_090a = DAT_10d8_090a + 1;
    *(undefined1 *)(iVar5 + 7) = (undefined1)param_1;
    return iVar5;
  }
  bVar1 = *param_2;
  if (bVar1 == 0x74) {
LAB_1010_04d6:
    if (!bVar3) {
      bVar3 = true;
      goto LAB_1010_0493;
    }
  }
  else {
    if (0x74 < bVar1) goto LAB_1010_04b9;
    if (bVar1 == 0x2b) {
      if (*(char *)(iVar5 + 6) == 0x80) goto LAB_1010_04b9;
      *(undefined1 *)(iVar5 + 6) = 0x80;
      goto LAB_1010_0493;
    }
    if (bVar1 == 0x62) goto LAB_1010_04d6;
    if (bVar1 == 99) {
      if (bVar4) goto LAB_1010_04b9;
      bVar4 = true;
      *pbVar6 = *pbVar6 | 0x40;
      goto LAB_1010_0493;
    }
    if ((bVar1 == 0x6e) && (!bVar4)) {
      bVar4 = true;
      *pbVar6 = *pbVar6 & 0xbf;
      goto LAB_1010_0493;
    }
  }
LAB_1010_04b9:
  bVar2 = false;
  goto LAB_1010_0493;
}


