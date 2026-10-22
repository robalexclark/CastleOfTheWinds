// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:1394; signature and types are provisional.
// Calls: [FUN_1010_2308]
// Callers: [FUN_1010_01b0]

undefined2 * __cdecl16far
FUN_1010_1394(undefined2 param_1,byte *param_2,undefined2 param_3,undefined2 *param_4)

{
  byte bVar1;
  bool bVar2;
  bool bVar3;
  int iVar4;
  uint uVar5;
  undefined1 local_e;
  byte local_8;
  undefined1 local_6;
  
  local_8 = DAT_10f8_0964;
  bVar3 = false;
  bVar1 = *param_2;
  if (bVar1 == 0x77) {
    uVar5 = 0x301;
  }
  else {
    if (0x77 < bVar1) {
      return (undefined2 *)0x0;
    }
    if (bVar1 != 0x61) {
      if (bVar1 != 0x72) {
        return (undefined2 *)0x0;
      }
      uVar5 = 0;
      local_6 = 1;
      goto LAB_1010_13ca;
    }
    uVar5 = 0x109;
  }
  local_6 = 2;
LAB_1010_13ca:
  bVar2 = true;
LAB_1010_13cf:
  param_2 = param_2 + 1;
  if ((*param_2 == 0) || (!bVar2)) {
    iVar4 = FUN_1010_2308(param_1,uVar5,param_3,0x1a4);
    if (iVar4 < 0) {
      return (undefined2 *)0x0;
    }
    DAT_10f8_08fe = DAT_10f8_08fe + 1;
    *(undefined1 *)(param_4 + 3) = local_6;
    *param_4 = 0;
    param_4[2] = 0;
    local_e = (undefined1)iVar4;
    *(undefined1 *)((int)param_4 + 7) = local_e;
    *(byte *)(param_4 + 0x50) = local_8;
    param_4[1] = 0;
    param_4[0x52] = 0;
    return param_4;
  }
  bVar1 = *param_2;
  if (bVar1 == 0x74) {
    if ((uVar5 & 0xc000) == 0) {
      uVar5 = uVar5 | 0x4000;
      goto LAB_1010_13cf;
    }
  }
  else {
    if (0x74 < bVar1) goto LAB_1010_1400;
    if (bVar1 == 0x2b) {
      if ((uVar5 & 2) != 0) goto LAB_1010_1400;
      uVar5 = uVar5 & 0xfffe | 2;
      local_6 = 0x80;
      goto LAB_1010_13cf;
    }
    if (bVar1 == 0x62) {
      if ((uVar5 & 0xc000) == 0) {
        uVar5 = uVar5 | 0x8000;
        goto LAB_1010_13cf;
      }
    }
    else {
      if (bVar1 != 99) {
        if ((bVar1 != 0x6e) || (bVar3)) goto LAB_1010_1400;
        bVar3 = true;
        local_8 = local_8 & 0xbf;
        goto LAB_1010_13cf;
      }
      if (!bVar3) {
        bVar3 = true;
        local_8 = local_8 | 0x40;
        goto LAB_1010_13cf;
      }
    }
  }
LAB_1010_1400:
  bVar2 = false;
  goto LAB_1010_13cf;
}


