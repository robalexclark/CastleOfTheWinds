// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1078:0808; signature and types are provisional.
// Calls: [FUN_1010_08d8, FUN_1068_1956, FUN_1060_0000, FUN_1060_4d72]
// Callers: [FUN_1020_0ed0, FUN_1048_0e4c, FUN_1028_0f00, FUN_10a8_1308, FUN_1038_0af6, FUN_1038_0e2e, CALLOBJECTDLGPROC, FUN_1028_04c4, FUN_1068_0326, FUN_1018_0f7a, FUN_1020_1acc, OBJLISTWNDPROC, INVENTORYWNDPROC, FUN_1030_02c8, FUN_1048_0948]

void __stdcall16far FUN_1078_0808(undefined2 param_1,int param_2,char *param_3,undefined2 *param_4)

{
  char *pcVar1;
  char *pcVar2;
  byte bVar3;
  byte bVar4;
  byte *pbVar5;
  undefined2 uVar6;
  int iVar7;
  uint uVar8;
  uint uVar9;
  undefined2 *puVar10;
  int *piVar11;
  char *pcVar12;
  char *pcVar13;
  int iVar14;
  int iVar15;
  
  pbVar5 = (byte *)*param_4;
  bVar3 = pbVar5[1];
  bVar4 = *pbVar5;
  if (((pbVar5[9] & 1) != 0) && ((*(int *)(pbVar5 + 6) == 0 || (param_2 != 0)))) {
    uVar8 = (pbVar5[9] & 6) >> 1;
    if (uVar8 == 0) {
      uVar8 = (uint)bVar4;
      if (((bVar4 < 6) || ((uVar8 != 0xb && 4 < (int)(uVar8 - 6) && (uVar8 != 0xe)))) ||
         (bVar3 == 0)) goto LAB_1078_08b0;
      uVar6 = 0x313;
    }
    else if (uVar8 == 1) {
      if ((((bVar4 == 1) || (bVar4 == 2)) || (bVar4 == 3)) || (bVar4 == 4)) goto LAB_1078_08b0;
      uVar6 = 0x30b;
    }
    else if (uVar8 == 2) {
      uVar6 = 0x311;
    }
    else {
      uVar6 = 0x31a;
    }
    iVar7 = FUN_1060_0000(param_3,uVar6);
    param_3 = param_3 + iVar7 + -1;
  }
LAB_1078_08b0:
  switch(*pbVar5) {
  case 1:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) {
LAB_1078_0a94:
      puVar10 = *(undefined2 **)(pbVar5 + 6);
LAB_1078_0a97:
      pcVar13 = (char *)*puVar10;
      uVar8 = 0xffff;
      do {
        if (uVar8 == 0) break;
        uVar8 = uVar8 - 1;
        pcVar1 = pcVar13;
        pcVar13 = pcVar13 + 1;
      } while (*pcVar1 != '\0');
      uVar8 = ~uVar8;
      pcVar13 = pcVar13 + -uVar8;
      for (uVar9 = uVar8 >> 1; uVar9 != 0; uVar9 = uVar9 - 1) {
        pcVar2 = param_3;
        param_3 = param_3 + 2;
        pcVar1 = pcVar13;
        pcVar13 = pcVar13 + 2;
        *(undefined2 *)pcVar2 = *(undefined2 *)pcVar1;
      }
      for (uVar8 = (uint)((uVar8 & 1) != 0); uVar8 != 0; uVar8 = uVar8 - 1) {
        pcVar2 = param_3;
        param_3 = param_3 + 1;
        pcVar1 = pcVar13;
        pcVar13 = pcVar13 + 1;
        *pcVar2 = *pcVar1;
      }
      return;
    }
    if (((pbVar5[9] & 1) != 0) || (iVar7 = FUN_1068_1956(0,pbVar5), iVar7 != 0)) {
      piVar11 = (int *)((uint)bVar3 * 6 + 0x2b6);
      goto LAB_1078_093c;
    }
    iVar15 = 0x1b0;
    iVar14 = 0x150;
LAB_1078_0923:
    iVar7 = 0x33;
    goto LAB_1078_0ddb;
  case 2:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0a94;
    if (bVar3 != 1) {
      if (((pbVar5[9] & 1) == 0) && (iVar7 = FUN_1068_1956(0,pbVar5), iVar7 == 0)) {
        iVar15 = 0x1b0;
        iVar14 = 0x149;
        goto LAB_1078_0923;
      }
      piVar11 = (int *)((uint)bVar3 * 4 + 0x3b8);
      goto LAB_1078_0d6c;
    }
    if (((pbVar5[9] & 1) != 0) || (*(char *)(*(int *)(pbVar5 + 0x10) * 0xc + 0x63e) != -1)) {
      iVar7 = 0x3e;
      iVar15 = *(int *)(*(int *)(pbVar5 + 0x10) * 0xc + 0x63a);
      goto LAB_1078_0dd8;
    }
    iVar7 = 0x208;
    break;
  case 3:
    iVar7 = (uint)bVar3 * 4;
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) {
      pcVar13 = (char *)**(undefined2 **)(pbVar5 + 6);
      uVar8 = 0xffff;
      do {
        if (uVar8 == 0) break;
        uVar8 = uVar8 - 1;
        pcVar1 = pcVar13;
        pcVar13 = pcVar13 + 1;
      } while (*pcVar1 != '\0');
      uVar8 = ~uVar8;
      pcVar13 = pcVar13 + -uVar8;
      pcVar12 = param_3;
      for (uVar9 = uVar8 >> 1; uVar9 != 0; uVar9 = uVar9 - 1) {
        pcVar2 = pcVar12;
        pcVar12 = pcVar12 + 2;
        pcVar1 = pcVar13;
        pcVar13 = pcVar13 + 2;
        *(undefined2 *)pcVar2 = *(undefined2 *)pcVar1;
      }
      for (uVar8 = (uint)((uVar8 & 1) != 0); uVar8 != 0; uVar8 = uVar8 - 1) {
        pcVar2 = pcVar12;
        pcVar12 = pcVar12 + 1;
        pcVar1 = pcVar13;
        pcVar13 = pcVar13 + 1;
        *pcVar2 = *pcVar1;
      }
    }
    else if (*(int *)(iVar7 + 0x252) == 0) {
      FUN_1060_0000(param_3,*(undefined2 *)(iVar7 + 0x254));
    }
    else {
      FUN_1060_4d72(0,0,0,*(uint *)(pbVar5 + 0xe) >> 2,*(undefined2 *)(iVar7 + 0x254),
                    *(int *)(iVar7 + 0x252),param_3);
    }
    if ((pbVar5[9] & 1) != 0) {
      return;
    }
    iVar7 = FUN_1068_1956(0,pbVar5);
    if (iVar7 != 0) {
      uVar6 = 0x4ee;
LAB_1078_0b02:
      iVar7 = FUN_1010_08d8(param_3,uVar6);
      param_3[iVar7] = '\0';
      return;
    }
    iVar7 = 0x141;
    break;
  case 4:
    iVar7 = (uint)bVar3 * 4;
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0a94;
    if (*(int *)(iVar7 + 0x77a) == 0) {
      FUN_1060_0000(param_3,*(undefined2 *)(iVar7 + 0x77c));
    }
    else {
      FUN_1060_4d72(0,0,0,*(uint *)(pbVar5 + 0xe) >> 2,*(undefined2 *)(iVar7 + 0x77c),
                    *(int *)(iVar7 + 0x77a),param_3);
    }
    if ((pbVar5[9] & 1) != 0) {
      return;
    }
    iVar7 = FUN_1068_1956(0,pbVar5);
    if (iVar7 != 0) {
      uVar6 = 0x4f9;
      goto LAB_1078_0b02;
    }
    iVar7 = 0x14d;
    break;
  case 5:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0a94;
    if ((pbVar5[9] & 1) == 0) {
      iVar15 = 0x24c;
      iVar14 = 0x14c;
      goto LAB_1078_0923;
    }
    iVar7 = *(int *)((uint)bVar3 * 4 + 0x540);
    iVar15 = *(int *)((uint)bVar3 * 4 + 0x53e);
    goto LAB_1078_0dd8;
  case 6:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) {
LAB_1078_0daf:
      puVar10 = *(undefined2 **)(pbVar5 + 6);
      goto LAB_1078_0a97;
    }
    piVar11 = (int *)((uint)bVar3 * 0xd + 0x454);
    goto LAB_1078_0dc5;
  case 7:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0daf;
    piVar11 = (int *)((uint)bVar3 * 0xc + 0x6f6);
LAB_1078_0d6c:
    iVar7 = *piVar11;
    iVar15 = piVar11[1];
    goto LAB_1078_0dd8;
  case 8:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0daf;
    piVar11 = (int *)((uint)bVar3 * 0xe + 0x5e8);
LAB_1078_093c:
    iVar7 = *piVar11;
    iVar15 = piVar11[1];
    iVar14 = piVar11[2];
    goto LAB_1078_0ddb;
  case 9:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0daf;
    piVar11 = (int *)((uint)bVar3 * 0xe + 0x56a);
LAB_1078_0c43:
    if (*piVar11 != 0) {
      iVar7 = *piVar11;
      iVar15 = piVar11[1];
      iVar14 = piVar11[2];
      goto LAB_1078_0ddb;
    }
    goto LAB_1078_0c5c;
  case 10:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0a94;
    if ((pbVar5[9] & 1) != 0) {
      piVar11 = (int *)((uint)bVar3 * 6 + 0x6ac);
      goto LAB_1078_0c43;
    }
    iVar7 = 0x14b;
    break;
  case 0xb:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0a94;
    if ((pbVar5[9] & 1) != 0) {
      piVar11 = (int *)((uint)bVar3 * 6 + 0x7de);
      goto LAB_1078_0c43;
    }
    iVar7 = 0x146;
    break;
  case 0xc:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0a94;
    if ((pbVar5[9] & 1) == 0) {
      iVar15 = 0x1b0;
      iVar14 = 0x144;
      goto LAB_1078_0923;
    }
    piVar11 = (int *)((uint)bVar3 * 4 + 0x7be);
    iVar7 = *piVar11;
    if (iVar7 == 0) {
      iVar7 = *(int *)((pbVar5[0xb] & 7) * 2 + 0x2ae);
    }
    goto LAB_1078_0dd4;
  case 0xd:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0a94;
    if ((pbVar5[9] & 1) == 0) {
      iVar15 = 0x1b0;
      iVar14 = 0x145;
      goto LAB_1078_0923;
    }
    iVar7 = 0x13;
    iVar15 = *(int *)((uint)bVar3 * 2 + 0x244);
    goto LAB_1078_0dd8;
  case 0xe:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0a94;
    if ((pbVar5[9] & 1) != 0) {
      piVar11 = (int *)((uint)bVar3 * 4 + 0x21c);
      goto LAB_1078_0d6c;
    }
    iVar7 = 0x147;
    break;
  case 0xf:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0daf;
    iVar7 = 0x36;
    iVar15 = *(int *)((uint)bVar3 * 2 + 0x2a2);
LAB_1078_0dd8:
    iVar14 = 0;
LAB_1078_0ddb:
    uVar6 = 0;
LAB_1078_0ddc:
    FUN_1060_4d72(0,0,uVar6,iVar14,iVar15,iVar7,param_3);
    return;
  case 0x10:
    if ((param_2 == 0) && (*(int *)(pbVar5 + 6) != 0)) goto LAB_1078_0daf;
    piVar11 = (int *)((uint)bVar3 * 4 + 0x6be);
LAB_1078_0dc5:
    if (*piVar11 != 0) {
      iVar7 = *piVar11;
LAB_1078_0dd4:
      iVar15 = piVar11[1];
      goto LAB_1078_0dd8;
    }
LAB_1078_0c5c:
    iVar7 = piVar11[1];
    break;
  case 0x11:
    iVar7 = 0x151;
    break;
  case 0x12:
    iVar7 = *(int *)((uint)bVar3 * 4 + 0x796);
    iVar15 = *(int *)(pbVar5 + 0x12);
    iVar14 = *(int *)(pbVar5 + 0x14);
    uVar6 = *(undefined2 *)((uint)bVar3 * 4 + 0x798);
    goto LAB_1078_0ddc;
  case 0x13:
    if ((pbVar5[9] & 1) == 0) {
      iVar7 = 0x398;
    }
    else {
      iVar7 = 0x3eb;
    }
    break;
  case 0x14:
    iVar7 = 0x3e9;
    break;
  default:
    goto switchD_1078_08c3_default;
  }
  FUN_1060_0000(param_3,iVar7);
switchD_1078_08c3_default:
  return;
}


