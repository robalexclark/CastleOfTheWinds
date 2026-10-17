// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1080:118e; signature and types are provisional.
// Calls: [FUN_1060_4d72, FUN_1048_00ca, FUN_1048_0298, FUN_1080_15a0, FUN_1060_0000, FUN_1048_057e, FUN_1000_1e96]
// Callers: [FUN_1080_070a, FUN_1090_224c, FUN_1058_0f56, FUN_10a8_0e90]

void __stdcall16far FUN_1080_118e(undefined2 param_1,uint param_2,int param_3,uint param_4)

{
  char *pcVar1;
  char *pcVar2;
  char cVar3;
  int iVar4;
  undefined2 uVar5;
  uint uVar6;
  uint uVar7;
  int unaff_BP;
  char *pcVar8;
  char *pcVar9;
  undefined2 unaff_SS;
  undefined2 uVar10;
  char local_58 [80];
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  if (param_4 == 0x40) {
    DAT_10f8_4d16 = DAT_10f8_4d16 + param_3;
    if (param_3 < 0) {
LAB_1080_1427:
      uVar5 = 0x2ba;
    }
    else {
LAB_1080_1437:
      uVar5 = 0x2b9;
    }
    FUN_1048_0298(param_1,uVar5);
    uVar5 = 2;
LAB_1080_13cc:
    FUN_1048_057e(uVar5);
    return;
  }
  if (0x40 < param_4) {
    return;
  }
  cVar3 = (char)param_4;
  if (cVar3 == '8') {
LAB_1080_1448:
    DAT_10f8_4d0e = DAT_10f8_4d0e + param_3;
    return;
  }
  if ('8' < cVar3) {
    if (cVar3 != '<') {
      return;
    }
    DAT_10f8_4d14 = DAT_10f8_4d14 + param_3;
    if (0 < param_3) goto LAB_1080_1427;
    goto LAB_1080_1437;
  }
  switch(CONCAT11((char)(param_4 >> 8),cVar3 + -1)) {
  case 0:
    DAT_10f8_4d10 = DAT_10f8_4d10 + param_3;
    break;
  case 1:
    DAT_10f8_4d12 = DAT_10f8_4d12 + param_3;
    break;
  case 2:
    if (param_3 < 1) {
      uVar5 = 0x370;
    }
    else {
      uVar5 = 0x36f;
    }
    FUN_1060_4d72(0,0,0,0,uVar5,0x69,local_58);
    FUN_1048_00ca(param_1,local_58);
    goto LAB_1080_1448;
  case 3:
  case 4:
  case 5:
  case 6:
    local_6 = param_4 - 4;
    FUN_1080_15a0(0xffff,local_6);
    if ((param_2 & 1) == 0) {
      if ((param_2 & 2) == 0) {
        if ((param_2 & 4) == 0) {
          if ((param_2 & 8) != 0) {
            ((undefined1 *)&DAT_10f8_4cf8)[local_6] =
                 ((undefined1 *)&DAT_10f8_4cf8)[local_6] + (char)param_3;
          }
        }
        else {
          ((undefined1 *)&DAT_10f8_4cf0)[local_6] =
               ((undefined1 *)&DAT_10f8_4cf0)[local_6] + (char)param_3;
        }
      }
      else {
        ((undefined1 *)&DAT_10f8_4cf4)[local_6] =
             ((undefined1 *)&DAT_10f8_4cf4)[local_6] + (char)param_3;
      }
    }
    else {
      pcVar1 = (char *)((int)(undefined2 *)&DAT_10f8_4ce8 + local_6);
      *pcVar1 = *pcVar1 + (char)param_3;
      if (*pcVar1 < '\0') {
        *(undefined1 *)((int)(undefined2 *)&DAT_10f8_4ce8 + local_6) = 0;
      }
    }
    local_8 = (int)*(char *)((int)(undefined2 *)&DAT_10f8_4ce8 + local_6) +
              (int)(char)((undefined1 *)&DAT_10f8_4cf8)[local_6] +
              (int)(char)((undefined1 *)&DAT_10f8_4cf4)[local_6] +
              (int)(char)((undefined1 *)&DAT_10f8_4cf0)[local_6];
    if (local_8 < 0) {
      FUN_1060_4d72(0,0,0,0,0x393,0x3a,(undefined2 *)&DAT_10f8_4d8e);
      FUN_1060_0000(local_58,local_6 + 0x191);
      pcVar8 = local_58;
      uVar6 = 0xffff;
      do {
        if (uVar6 == 0) break;
        uVar6 = uVar6 - 1;
        pcVar1 = pcVar8;
        pcVar8 = pcVar8 + 1;
      } while (*pcVar1 != '\0');
      uVar6 = ~uVar6;
      pcVar8 = pcVar8 + -uVar6;
      pcVar9 = (char *)&DAT_10f8_4d8e;
      iVar4 = -1;
      do {
        if (iVar4 == 0) break;
        iVar4 = iVar4 + -1;
        pcVar1 = pcVar9;
        pcVar9 = pcVar9 + 1;
      } while (*pcVar1 != '\0');
      pcVar9 = pcVar9 + -1;
      for (uVar7 = uVar6 >> 1; uVar7 != 0; uVar7 = uVar7 - 1) {
        pcVar2 = pcVar9;
        pcVar9 = pcVar9 + 2;
        pcVar1 = pcVar8;
        pcVar8 = pcVar8 + 2;
        *(undefined2 *)pcVar2 = *(undefined2 *)pcVar1;
      }
      for (uVar6 = (uint)((uVar6 & 1) != 0); uVar6 != 0; uVar6 = uVar6 - 1) {
        pcVar2 = pcVar9;
        pcVar9 = pcVar9 + 1;
        pcVar1 = pcVar8;
        pcVar8 = pcVar8 + 1;
        *pcVar2 = *pcVar1;
      }
      FUN_1000_1e96(4);
    }
    if (100 < local_8) {
      local_8 = 100;
    }
    if (local_8 < 0) {
      local_8 = 0;
    }
    ((undefined1 *)&DAT_10f8_4cec)[local_6] = (char)local_8;
    FUN_1080_15a0(1,local_6);
    if (param_3 != 0) {
      if (param_3 < 1) {
        uVar5 = *(undefined2 *)(param_4 * 2 + 0x1453);
      }
      else {
        uVar5 = *(undefined2 *)(param_4 * 2 + 0x145b);
      }
      FUN_1060_4d72(0,0,0,0,uVar5,0x69,local_58);
      FUN_1048_00ca(param_1,local_58);
    }
    if (0x13 < local_8) {
      return;
    }
    uVar5 = 0xdc;
    iVar4 = param_4 + 0x18d;
    uVar10 = 0;
    goto LAB_1080_1399;
  case 9:
    DAT_10f8_4cfc = DAT_10f8_4cfc + param_3;
    if ((param_2 & 1) != 0) {
      DAT_10f8_4cfe = DAT_10f8_4cfe + param_3;
    }
    if ((param_2 & 4) != 0) {
      DAT_10f8_4d2a = DAT_10f8_4d2a + param_3;
    }
    uVar5 = 0;
    goto LAB_1080_13cc;
  case 10:
    DAT_10f8_4d04 = DAT_10f8_4d04 + param_3;
    break;
  case 0xb:
    DAT_10f8_4d00 = DAT_10f8_4d00 + param_3;
    if ((param_2 & 1) != 0) {
      DAT_10f8_4d02 = DAT_10f8_4d02 + param_3;
    }
    FUN_1048_057e(1);
    uVar5 = 0x33;
    if (param_3 < 1) {
      iVar4 = 0x28f;
    }
    else {
      iVar4 = 0x3c7;
    }
    uVar10 = 0x1ad;
LAB_1080_1399:
    FUN_1060_4d72(0,0,0,uVar10,iVar4,uVar5,local_58);
    FUN_1048_00ca(param_1,local_58);
  }
  return;
}


