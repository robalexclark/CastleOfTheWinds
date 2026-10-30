// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:1094; signature and types are provisional.
// Calls: [FUN_1030_00ca, FUN_1048_0000, FUN_1048_4fd4, FUN_1068_14a6, FUN_1000_1e7a, FUN_1030_0298, FUN_1030_0546]
// Callers: [FUN_1068_070a, FUN_1040_0f54, FUN_1078_440c, FUN_1090_0e90]

void __stdcall16far FUN_1068_1094(undefined2 param_1,uint param_2,int param_3,uint param_4)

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
  uStack_4 = 0x10d8;
  if (param_4 == 0x40) {
    DAT_10d8_4e1c = DAT_10d8_4e1c + param_3;
    if (param_3 < 0) {
LAB_1068_132d:
      uVar5 = 0x2ba;
    }
    else {
LAB_1068_133d:
      uVar5 = 0x2b9;
    }
    FUN_1030_0298(param_1,uVar5);
    uVar5 = 2;
LAB_1068_12d2:
    FUN_1030_0546(uVar5);
    return;
  }
  if (0x40 < param_4) {
    return;
  }
  cVar3 = (char)param_4;
  if (cVar3 == '8') {
LAB_1068_134e:
    DAT_10d8_4e14 = DAT_10d8_4e14 + param_3;
    return;
  }
  if ('8' < cVar3) {
    if (cVar3 != '<') {
      return;
    }
    DAT_10d8_4e1a = DAT_10d8_4e1a + param_3;
    if (0 < param_3) goto LAB_1068_132d;
    goto LAB_1068_133d;
  }
  switch(CONCAT11((char)(param_4 >> 8),cVar3 + -1)) {
  case 0:
    DAT_10d8_4e16 = DAT_10d8_4e16 + param_3;
    break;
  case 1:
    DAT_10d8_4e18 = DAT_10d8_4e18 + param_3;
    break;
  case 2:
    if (param_3 < 1) {
      uVar5 = 0x370;
    }
    else {
      uVar5 = 0x36f;
    }
    FUN_1048_4fd4(0,0,0,0,uVar5,0x69,local_58);
    FUN_1030_00ca(param_1,local_58);
    goto LAB_1068_134e;
  case 3:
  case 4:
  case 5:
  case 6:
    local_6 = param_4 - 4;
    FUN_1068_14a6(0xffff,local_6);
    if ((param_2 & 1) == 0) {
      if ((param_2 & 2) == 0) {
        if ((param_2 & 4) == 0) {
          if ((param_2 & 8) != 0) {
            ((undefined1 *)&DAT_10d8_4dfe)[local_6] =
                 ((undefined1 *)&DAT_10d8_4dfe)[local_6] + (char)param_3;
          }
        }
        else {
          ((undefined1 *)&DAT_10d8_4df6)[local_6] =
               ((undefined1 *)&DAT_10d8_4df6)[local_6] + (char)param_3;
        }
      }
      else {
        ((undefined1 *)&DAT_10d8_4dfa)[local_6] =
             ((undefined1 *)&DAT_10d8_4dfa)[local_6] + (char)param_3;
      }
    }
    else {
      pcVar1 = (char *)((int)(undefined2 *)&DAT_10d8_4dee + local_6);
      *pcVar1 = *pcVar1 + (char)param_3;
      if (*pcVar1 < '\0') {
        *(undefined1 *)((int)(undefined2 *)&DAT_10d8_4dee + local_6) = 0;
      }
    }
    local_8 = (int)*(char *)((int)(undefined2 *)&DAT_10d8_4dee + local_6) +
              (int)(char)((undefined1 *)&DAT_10d8_4dfe)[local_6] +
              (int)(char)((undefined1 *)&DAT_10d8_4dfa)[local_6] +
              (int)(char)((undefined1 *)&DAT_10d8_4df6)[local_6];
    if (local_8 < 0) {
      FUN_1048_4fd4(0,0,0,0,0x393,0x3a,(undefined2 *)&DAT_10d8_4e94);
      FUN_1048_0000(local_58,local_6 + 0x191);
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
      pcVar9 = (char *)&DAT_10d8_4e94;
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
      FUN_1000_1e7a(4);
    }
    if (100 < local_8) {
      local_8 = 100;
    }
    if (local_8 < 0) {
      local_8 = 0;
    }
    ((undefined1 *)&DAT_10d8_4df2)[local_6] = (char)local_8;
    FUN_1068_14a6(1,local_6);
    if (param_3 != 0) {
      if (param_3 < 1) {
        uVar5 = *(undefined2 *)(param_4 * 2 + 0x1359);
      }
      else {
        uVar5 = *(undefined2 *)(param_4 * 2 + 0x1361);
      }
      FUN_1048_4fd4(0,0,0,0,uVar5,0x69,local_58);
      FUN_1030_00ca(param_1,local_58);
    }
    if (0x13 < local_8) {
      return;
    }
    uVar5 = 0xdc;
    iVar4 = param_4 + 0x18d;
    uVar10 = 0;
    goto LAB_1068_129f;
  case 9:
    DAT_10d8_4e02 = DAT_10d8_4e02 + param_3;
    if ((param_2 & 1) != 0) {
      DAT_10d8_4e04 = DAT_10d8_4e04 + param_3;
    }
    if ((param_2 & 4) != 0) {
      DAT_10d8_4e30 = DAT_10d8_4e30 + param_3;
    }
    uVar5 = 0;
    goto LAB_1068_12d2;
  case 10:
    DAT_10d8_4e0a = DAT_10d8_4e0a + param_3;
    break;
  case 0xb:
    DAT_10d8_4e06 = DAT_10d8_4e06 + param_3;
    if ((param_2 & 1) != 0) {
      DAT_10d8_4e08 = DAT_10d8_4e08 + param_3;
    }
    FUN_1030_0546(1);
    uVar5 = 0x33;
    if (param_3 < 1) {
      iVar4 = 0x28f;
    }
    else {
      iVar4 = 0x3c7;
    }
    uVar10 = 0x1ad;
LAB_1068_129f:
    FUN_1048_4fd4(0,0,0,uVar10,iVar4,uVar5,local_58);
    FUN_1030_00ca(param_1,local_58);
  }
  return;
}


