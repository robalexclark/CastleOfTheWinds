// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:0c6c; signature and types are provisional.
// Calls: [FUN_1088_1504, FUN_1038_1130, FUN_1038_24ce, FUN_1040_0394, FUN_1040_04fa, FUN_1040_031a, FUN_1038_21c4, FUN_1038_1edc, FUN_1038_1da4, FUN_1038_1c9c, FUN_1038_1f24, FUN_1038_17fc, FUN_1038_10cc, FUN_1010_0846, FUN_1038_104a, FUN_1038_2012]
// Callers: [FUN_1038_09d0]

void __cdecl16far FUN_1038_0c6c(void)

{
  uint uVar1;
  int iVar2;
  uint uVar3;
  undefined2 uVar4;
  int iVar5;
  uint uVar6;
  uint uVar7;
  int iVar8;
  int unaff_BP;
  int *piVar9;
  int *piVar10;
  int *piVar11;
  int *piVar12;
  undefined2 local_1a;
  undefined2 local_18;
  undefined2 local_16;
  undefined2 local_14;
  int local_12;
  int local_10;
  int local_e;
  int local_c;
  uint local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  DAT_10d8_4fcf = DAT_10d8_4fcf | 0x80;
  FUN_1010_0846(&local_1a);
  iVar8 = DAT_10d8_0096 * 4;
  *(undefined2 *)(iVar8 + 0x4f48) = local_1a;
  *(undefined2 *)(iVar8 + 0x4f4a) = local_18;
  FUN_1040_0394(local_1a,local_18);
  local_8 = FUN_1040_031a(10);
  local_8 = local_8 + 10;
  local_a = (0xb - *(int *)(DAT_10d8_0096 * 0x24 + 0x3d98)) * 10;
  if ((int)local_a < 0) {
    local_a = 0;
  }
  uVar1 = DAT_10d8_0388 / 3;
  local_c = FUN_1040_031a(uVar1);
  local_c = uVar1 + local_c;
  uVar1 = DAT_10d8_038a / 3;
  local_e = FUN_1040_031a(uVar1);
  local_e = uVar1 + local_e;
  iVar8 = FUN_1040_031a(10);
  iVar8 = iVar8 + 4;
  iVar2 = FUN_1040_031a(10);
  iVar2 = iVar2 + 4;
  local_10 = local_c + iVar8;
  local_12 = local_e + iVar2;
  FUN_1038_104a(0,iVar2,iVar8,local_e,local_c);
  uVar1 = FUN_1040_031a(100);
  if (uVar1 < local_a) {
    FUN_1038_1c9c(local_e + iVar2,local_c + iVar8,local_e,local_c);
  }
  uVar1 = (DAT_10d8_038a >> 1) - local_e;
  uVar6 = (int)uVar1 >> 0xf;
  uVar3 = (DAT_10d8_0388 >> 1) - local_c;
  uVar7 = (int)uVar3 >> 0xf;
  if ((int)((uVar1 ^ uVar6) - uVar6) < (int)((uVar3 ^ uVar7) - uVar7)) {
    FUN_1038_1130(0,2,iVar2,iVar8,local_e,local_c);
    uVar4 = 6;
  }
  else {
    FUN_1038_1130(0,0,iVar2,iVar8,local_e,local_c);
    uVar4 = 4;
  }
  FUN_1038_1130(0,uVar4,iVar2,iVar8,local_e,local_c);
  if (*(int *)(DAT_10d8_0096 * 0x24 + 0x9f) != 0) {
    FUN_1038_24ce(&local_16,&local_14);
  }
  FUN_1038_2012(local_16,local_14);
  local_6 = 1;
  if (1 < local_8) {
    do {
      iVar8 = FUN_1040_031a(10);
      if (iVar8 == 0) {
        uVar4 = 0xffff;
        piVar12 = &local_c;
        piVar11 = &local_e;
        piVar10 = &local_10;
        piVar9 = &local_12;
        uVar1 = FUN_1040_031a(100);
        FUN_1038_21c4(uVar1 < local_a,piVar9,piVar10,piVar11,piVar12,uVar4);
      }
      else {
        iVar2 = FUN_1040_031a(8);
        iVar2 = iVar2 + 4;
        piVar12 = &local_c;
        piVar11 = &local_e;
        iVar8 = iVar2;
        iVar5 = FUN_1040_031a(8);
        iVar5 = iVar5 + 4;
        iVar8 = FUN_1038_17fc(iVar5,iVar8,piVar11,piVar12);
        if (iVar8 == 0) {
          local_6 = local_6 + -1;
          local_8 = local_8 + -1;
        }
        else {
          local_10 = local_c + iVar2;
          local_12 = local_e + iVar5;
          FUN_1038_104a(local_6,iVar5,iVar2,local_e,local_c);
          uVar1 = FUN_1040_031a(100);
          if (uVar1 < local_a) {
            FUN_1038_1c9c(local_e + iVar5,local_c + iVar2,local_e,local_c);
          }
          FUN_1038_10cc(0,iVar5,iVar2,local_e,local_c);
          FUN_1038_1130(0,4,iVar5,iVar2,local_e,local_c);
        }
      }
      local_6 = local_6 + 1;
    } while (local_6 < local_8);
  }
  FUN_1040_04fa(0,&local_e,&local_c);
  iVar8 = (local_c * 0x40 + local_e) * 3;
  *(undefined2 *)(iVar8 + 0xcf2) = CONCAT11((char)((uint)*(undefined2 *)(iVar8 + 0xcf2) >> 8),0x12);
  iVar8 = DAT_10d8_0096 * 0x24;
  *(undefined1 *)(iVar8 + 0x3da2) = (undefined1)local_c;
  *(undefined1 *)(iVar8 + 0x3da3) = (undefined1)local_e;
  if (3 < DAT_10d8_0096) {
    do {
      FUN_1040_04fa(0,&local_12,&local_10);
      iVar8 = FUN_1088_1504(local_12,local_10,local_e,local_c);
    } while (iVar8 != 0);
    iVar8 = (local_10 * 0x40 + local_12) * 3;
    *(undefined2 *)(iVar8 + 0xcf2) =
         CONCAT11((char)((uint)*(undefined2 *)(iVar8 + 0xcf2) >> 8),0x12);
    iVar8 = DAT_10d8_0096 * 0x24;
    *(undefined1 *)(iVar8 + 0x3da6) = (undefined1)local_10;
    *(undefined1 *)(iVar8 + 0x3da7) = (undefined1)local_12;
  }
  if (DAT_10d8_0096 != 0x1b) {
    FUN_1040_04fa(0,&local_e,&local_c);
    iVar8 = (local_c * 0x40 + local_e) * 3;
    *(undefined2 *)(iVar8 + 0xcf2) =
         CONCAT11((char)((uint)*(undefined2 *)(iVar8 + 0xcf2) >> 8),0x13);
    iVar8 = DAT_10d8_0096 * 0x24;
    *(undefined1 *)(iVar8 + 0x3daa) = (undefined1)local_c;
    *(undefined1 *)(iVar8 + 0x3dab) = (undefined1)local_e;
    do {
      FUN_1040_04fa(0,&local_12,&local_10);
      iVar8 = FUN_1088_1504(local_12,local_10,local_e,local_c);
    } while (iVar8 != 0);
    iVar8 = (local_10 * 0x40 + local_12) * 3;
    *(undefined2 *)(iVar8 + 0xcf2) =
         CONCAT11((char)((uint)*(undefined2 *)(iVar8 + 0xcf2) >> 8),0x13);
    iVar8 = DAT_10d8_0096 * 0x24;
    *(undefined1 *)(iVar8 + 0x3dae) = (undefined1)local_10;
    *(undefined1 *)(iVar8 + 0x3daf) = (undefined1)local_12;
  }
  FUN_1038_1da4();
  FUN_1038_1edc();
  FUN_1038_1f24();
  DAT_10d8_4fcf = DAT_10d8_4fcf & 0x7f;
  return;
}


