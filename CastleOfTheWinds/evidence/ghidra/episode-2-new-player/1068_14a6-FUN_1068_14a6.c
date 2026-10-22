// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1068:14a6; signature and types are provisional.
// Calls: [FUN_1068_1664, FUN_1000_1e7a, FUN_1030_0546, FUN_1048_4fd4, FUN_1048_0000]
// Callers: [FUN_1068_1094, FUN_1008_3168]

void __stdcall16far FUN_1068_14a6(int param_1,int param_2)

{
  char *pcVar1;
  char *pcVar2;
  int iVar3;
  uint uVar4;
  uint uVar5;
  int unaff_BP;
  char *pcVar6;
  char *pcVar7;
  undefined2 unaff_SS;
  char local_24 [32];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar3 = (int)(char)((undefined1 *)&DAT_10d8_4df2)[param_2];
  if (param_2 != 0) {
    if (param_2 == 1) {
      if (iVar3 < 0x41) {
        if (iVar3 < 0x20) {
          uVar5 = (int)(0x20U - iVar3) >> 0xf;
          iVar3 = (((int)((0x20U - iVar3 ^ uVar5) - uVar5) >> 2 ^ uVar5) - uVar5) * param_1 *
                  DAT_10d8_4e0a;
          DAT_10d8_4e06 = DAT_10d8_4e06 - iVar3;
          DAT_10d8_4e08 = DAT_10d8_4e08 - iVar3;
        }
      }
      else {
        iVar3 = ((iVar3 + -0x40) / 3) * param_1 * DAT_10d8_4e0a;
        DAT_10d8_4e06 = DAT_10d8_4e06 + iVar3;
        DAT_10d8_4e08 = DAT_10d8_4e08 + iVar3;
      }
      FUN_1030_0546(1);
      return;
    }
    if (param_2 != 2) {
      if (param_2 != 3) {
        return;
      }
      if (0x38 < iVar3) {
        DAT_10d8_4e14 = DAT_10d8_4e14 + (iVar3 + -0x38) * param_1;
      }
      if (0x3c < iVar3) {
        DAT_10d8_4e16 = DAT_10d8_4e16 + (iVar3 + -0x3c) * param_1;
        return;
      }
      if (0x1f < iVar3) {
        return;
      }
      param_1 = (iVar3 + -0x20) * param_1;
      DAT_10d8_4e14 = DAT_10d8_4e14 + param_1;
      DAT_10d8_4e16 = DAT_10d8_4e16 + param_1;
      return;
    }
    if (iVar3 < 0x39) {
      if (iVar3 < 0x20) {
        uVar5 = (int)(0x20U - iVar3) >> 0xf;
        iVar3 = (((int)((0x20U - iVar3 ^ uVar5) - uVar5) >> 2 ^ uVar5) - uVar5) * param_1 *
                DAT_10d8_4e0a;
        DAT_10d8_4e04 = DAT_10d8_4e04 - iVar3;
        DAT_10d8_4e02 = DAT_10d8_4e02 - iVar3;
      }
    }
    else {
      uVar5 = (int)(iVar3 - 0x38U) >> 0xf;
      iVar3 = (((int)((iVar3 - 0x38U ^ uVar5) - uVar5) >> 2 ^ uVar5) - uVar5) * DAT_10d8_4e0a *
              param_1;
      DAT_10d8_4e04 = DAT_10d8_4e04 + iVar3;
      DAT_10d8_4e02 = DAT_10d8_4e02 + iVar3;
    }
    FUN_1030_0546(0);
    if (param_1 != 1) {
      return;
    }
    if (0 < DAT_10d8_4e02) {
      return;
    }
    FUN_1048_4fd4(0,0,0,0,0x393,0x3a,(undefined2 *)&DAT_10d8_4e94);
    FUN_1048_0000(local_24,0x193);
    pcVar6 = local_24;
    uVar5 = 0xffff;
    do {
      if (uVar5 == 0) break;
      uVar5 = uVar5 - 1;
      pcVar1 = pcVar6;
      pcVar6 = pcVar6 + 1;
    } while (*pcVar1 != '\0');
    uVar5 = ~uVar5;
    pcVar6 = pcVar6 + -uVar5;
    pcVar7 = (char *)&DAT_10d8_4e94;
    iVar3 = -1;
    do {
      if (iVar3 == 0) break;
      iVar3 = iVar3 + -1;
      pcVar1 = pcVar7;
      pcVar7 = pcVar7 + 1;
    } while (*pcVar1 != '\0');
    pcVar7 = pcVar7 + -1;
    for (uVar4 = uVar5 >> 1; uVar4 != 0; uVar4 = uVar4 - 1) {
      pcVar2 = pcVar7;
      pcVar7 = pcVar7 + 2;
      pcVar1 = pcVar6;
      pcVar6 = pcVar6 + 2;
      *(undefined2 *)pcVar2 = *(undefined2 *)pcVar1;
    }
    for (uVar5 = (uint)((uVar5 & 1) != 0); uVar5 != 0; uVar5 = uVar5 - 1) {
      pcVar2 = pcVar7;
      pcVar7 = pcVar7 + 1;
      pcVar1 = pcVar6;
      pcVar6 = pcVar6 + 1;
      *pcVar2 = *pcVar1;
    }
    FUN_1000_1e7a(4);
    return;
  }
  if (iVar3 < 0x3d) {
    if (0x1f < iVar3) goto LAB_1068_14ff;
    uVar5 = iVar3 - 0x20;
  }
  else {
    uVar5 = iVar3 - 0x3c;
  }
  uVar4 = (int)uVar5 >> 0xf;
  DAT_10d8_4e18 = DAT_10d8_4e18 + (((int)((uVar5 ^ uVar4) - uVar4) >> 2 ^ uVar4) - uVar4) * param_1;
LAB_1068_14ff:
  FUN_1068_1664();
  return;
}


