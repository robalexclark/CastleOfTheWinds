// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:056c; signature and types are provisional.
// Calls: []
// Callers: [FUN_1040_0444]

undefined2 __stdcall16far FUN_1040_056c(uint param_1,uint param_2)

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
    iVar1 = (param_2 * 0x40 + param_1) * 3 + 0xce2;
    do {
      if ((*(byte *)(iVar1 + 1) & 0x20) == 0) break;
      iVar1 = iVar1 + -0xc0;
      uVar3 = uVar3 - 1;
    } while (uVar3 != 0);
  }
  uVar6 = param_2;
  if (param_2 < DAT_10f8_0480) {
    iVar1 = (param_2 * 0x40 + param_1) * 3 + 0xce2;
    do {
      if ((*(byte *)(iVar1 + 1) & 0x20) == 0) break;
      iVar1 = iVar1 + 0xc0;
      uVar6 = uVar6 + 1;
    } while (uVar6 < DAT_10f8_0480);
  }
  uVar4 = param_1;
  if (param_1 != 0) {
    iVar1 = (param_2 * 0x40 + param_1) * 3 + 0xce2;
    do {
      if ((*(byte *)(iVar1 + 1) & 0x20) == 0) break;
      iVar1 = iVar1 + -3;
      uVar4 = uVar4 - 1;
    } while (uVar4 != 0);
  }
  uVar5 = param_1;
  if (param_1 < DAT_10f8_0482) {
    iVar1 = (param_2 * 0x40 + param_1) * 3 + 0xce2;
    do {
      if ((*(byte *)(iVar1 + 1) & 0x20) == 0) break;
      iVar1 = iVar1 + 3;
      uVar5 = uVar5 + 1;
    } while (uVar5 < DAT_10f8_0482);
  }
  if ((uVar3 < DAT_10f8_4be8) && (param_2 - uVar3 < DAT_10f8_4d68)) {
    param_2 = (DAT_10f8_3cf6 - DAT_10f8_0334) - param_2;
    uVar3 = DAT_10f8_4be8 - uVar3;
    iVar2 = (param_2 - uVar3 & -(uint)(param_2 < uVar3)) + uVar3;
    if (iVar2 < 0) {
      iVar2 = 0;
    }
    iVar2 = -iVar2;
  }
  else {
    if ((uVar6 <= DAT_10f8_3cf6) || (DAT_10f8_4d68 <= uVar6 - param_2)) goto LAB_1040_067f;
    iVar2 = uVar6 - DAT_10f8_3cf6;
    iVar1 = iVar2;
    if ((DAT_10f8_4be8 < uVar3) &&
       (iVar1 = uVar3 - DAT_10f8_4be8, iVar2 < (int)(uVar3 - DAT_10f8_4be8))) {
      iVar1 = iVar2;
    }
    iVar2 = (param_2 - DAT_10f8_0334) - DAT_10f8_4be8;
    if (iVar1 < iVar2) {
      iVar2 = iVar1;
    }
    if (iVar2 < 0) {
      iVar2 = 0;
    }
  }
  DAT_10f8_4be8 = DAT_10f8_4be8 + iVar2;
  DAT_10f8_3cf6 = DAT_10f8_4be8 + DAT_10f8_4d68;
  local_10 = 1;
LAB_1040_067f:
  if ((uVar4 < DAT_10f8_3d84) && (param_1 - uVar4 < DAT_10f8_495e)) {
    uVar3 = (DAT_10f8_4dde - param_1) - DAT_10f8_0336;
    uVar4 = DAT_10f8_3d84 - uVar4;
    iVar2 = (uVar3 - uVar4 & -(uint)(uVar3 < uVar4)) + uVar4;
    if (iVar2 < 0) {
      iVar2 = 0;
    }
    iVar2 = -iVar2;
  }
  else {
    if (uVar5 <= DAT_10f8_4dde) {
      return local_10;
    }
    if (DAT_10f8_495e <= uVar5 - param_1) {
      return local_10;
    }
    iVar2 = uVar5 - DAT_10f8_4dde;
    iVar1 = iVar2;
    if ((DAT_10f8_3d84 < uVar4) &&
       (iVar1 = uVar4 - DAT_10f8_3d84, iVar2 < (int)(uVar4 - DAT_10f8_3d84))) {
      iVar1 = iVar2;
    }
    iVar2 = (param_1 - DAT_10f8_3d84) - DAT_10f8_0336;
    if (iVar1 < iVar2) {
      iVar2 = iVar1;
    }
    if (iVar2 < 0) {
      iVar2 = 0;
    }
  }
  DAT_10f8_3d84 = DAT_10f8_3d84 + iVar2;
  DAT_10f8_4dde = DAT_10f8_3d84 + DAT_10f8_495e;
  return 1;
}


