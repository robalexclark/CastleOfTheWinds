// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:058c; signature and types are provisional.
// Calls: []
// Callers: [FUN_1028_0464]

undefined2 __stdcall16far FUN_1028_058c(uint param_1,uint param_2)

{
  int iVar1;
  int iVar2;
  uint uVar3;
  uint uVar4;
  uint uVar5;
  uint uVar6;
  undefined2 local_10;
  
  local_10 = 0;
  uVar3 = param_2;
  if (param_2 != 0) {
    iVar1 = (param_2 * 0x40 + param_1) * 3 + 0xcf2;
    do {
      if ((*(byte *)(iVar1 + 1) & 0x20) == 0) break;
      iVar1 = iVar1 + -0xc0;
      uVar3 = uVar3 - 1;
    } while (uVar3 != 0);
  }
  uVar6 = param_2;
  if (param_2 < DAT_10d8_0388) {
    iVar1 = (param_2 * 0x40 + param_1) * 3 + 0xcf2;
    do {
      if ((*(byte *)(iVar1 + 1) & 0x20) == 0) break;
      iVar1 = iVar1 + 0xc0;
      uVar6 = uVar6 + 1;
    } while (uVar6 < DAT_10d8_0388);
  }
  uVar4 = param_1;
  if (param_1 != 0) {
    iVar1 = (param_2 * 0x40 + param_1) * 3 + 0xcf2;
    do {
      if ((*(byte *)(iVar1 + 1) & 0x20) == 0) break;
      iVar1 = iVar1 + -3;
      uVar4 = uVar4 - 1;
    } while (uVar4 != 0);
  }
  uVar5 = param_1;
  if (param_1 < DAT_10d8_038a) {
    iVar1 = (param_2 * 0x40 + param_1) * 3 + 0xcf2;
    do {
      if ((*(byte *)(iVar1 + 1) & 0x20) == 0) break;
      iVar1 = iVar1 + 3;
      uVar5 = uVar5 + 1;
    } while (uVar5 < DAT_10d8_038a);
  }
  if ((uVar3 < DAT_10d8_4cee) && (param_2 - uVar3 < DAT_10d8_4e6e)) {
    param_2 = (DAT_10d8_3d06 - DAT_10d8_0242) - param_2;
    uVar3 = DAT_10d8_4cee - uVar3;
    iVar2 = (param_2 - uVar3 & -(uint)(param_2 < uVar3)) + uVar3;
    if (iVar2 < 0) {
      iVar2 = 0;
    }
    iVar2 = -iVar2;
  }
  else {
    if ((uVar6 <= DAT_10d8_3d06) || (DAT_10d8_4e6e <= uVar6 - param_2)) goto LAB_1028_069e;
    iVar2 = uVar6 - DAT_10d8_3d06;
    iVar1 = iVar2;
    if ((DAT_10d8_4cee < uVar3) &&
       (iVar1 = uVar3 - DAT_10d8_4cee, iVar2 < (int)(uVar3 - DAT_10d8_4cee))) {
      iVar1 = iVar2;
    }
    iVar2 = (param_2 - DAT_10d8_0242) - DAT_10d8_4cee;
    if (iVar1 < iVar2) {
      iVar2 = iVar1;
    }
    if (iVar2 < 0) {
      iVar2 = 0;
    }
  }
  DAT_10d8_4cee = DAT_10d8_4cee + iVar2;
  DAT_10d8_3d06 = DAT_10d8_4cee + DAT_10d8_4e6e;
  local_10 = 1;
LAB_1028_069e:
  if ((uVar4 < DAT_10d8_3d92) && (param_1 - uVar4 < DAT_10d8_4a64)) {
    param_1 = (DAT_10d8_4ee4 - DAT_10d8_0244) - param_1;
    uVar4 = DAT_10d8_3d92 - uVar4;
    iVar2 = (param_1 - uVar4 & -(uint)(param_1 < uVar4)) + uVar4;
    if (iVar2 < 0) {
      iVar2 = 0;
    }
    iVar2 = -iVar2;
  }
  else {
    if (uVar5 <= DAT_10d8_4ee4) {
      return local_10;
    }
    if (DAT_10d8_4a64 <= uVar5 - param_1) {
      return local_10;
    }
    iVar2 = uVar5 - DAT_10d8_4ee4;
    iVar1 = iVar2;
    if ((DAT_10d8_3d92 < uVar4) &&
       (iVar1 = uVar4 - DAT_10d8_3d92, iVar2 < (int)(uVar4 - DAT_10d8_3d92))) {
      iVar1 = iVar2;
    }
    iVar2 = (param_1 - DAT_10d8_0244) - DAT_10d8_3d92;
    if (iVar1 < iVar2) {
      iVar2 = iVar1;
    }
    if (iVar2 < 0) {
      iVar2 = 0;
    }
  }
  DAT_10d8_3d92 = DAT_10d8_3d92 + iVar2;
  DAT_10d8_4ee4 = DAT_10d8_3d92 + DAT_10d8_4a64;
  return 1;
}


