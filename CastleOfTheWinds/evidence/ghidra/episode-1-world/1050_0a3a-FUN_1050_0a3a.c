// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:0a3a; signature and types are provisional.
// Calls: [FUN_1050_15e8, FUN_1010_0846, FUN_1050_224c, FUN_1058_04f4, FUN_1050_1ef8, FUN_1050_1b90, FUN_1058_038e, FUN_1050_0f16, FUN_1050_0e30, FUN_1050_1a88, FUN_1050_1dbc, FUN_1050_1e02, FUN_1050_1f42, FUN_1058_0314, FUN_10a0_14ce, FUN_1050_0eb2]
// Callers: [FUN_1050_0694]

void __cdecl16far FUN_1050_0a3a(void)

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
  uStack_4 = 0x10f8;
  DAT_10f8_4eb7 = DAT_10f8_4eb7 | 0x80;
  FUN_1010_0846(&local_1a);
  iVar8 = DAT_10f8_0096 * 4;
  *(undefined2 *)(iVar8 + 0x4e48) = local_1a;
  *(undefined2 *)(iVar8 + 0x4e4a) = local_18;
  FUN_1058_038e(local_1a,local_18);
  local_8 = FUN_1058_0314(10);
  local_8 = local_8 + 10;
  local_a = (0xb - *(int *)(DAT_10f8_0096 * 0x24 + 0x3d88)) * 10;
  if ((int)local_a < 0) {
    local_a = 0;
  }
  uVar1 = DAT_10f8_0480 / 3;
  local_c = FUN_1058_0314(uVar1);
  local_c = uVar1 + local_c;
  uVar1 = DAT_10f8_0482 / 3;
  local_e = FUN_1058_0314(uVar1);
  local_e = uVar1 + local_e;
  iVar8 = FUN_1058_0314(10);
  iVar8 = iVar8 + 4;
  iVar2 = FUN_1058_0314(10);
  iVar2 = iVar2 + 4;
  local_10 = local_c + iVar8;
  local_12 = local_e + iVar2;
  FUN_1050_0e30(0,iVar2,iVar8,local_e,local_c);
  uVar1 = FUN_1058_0314(100);
  if (uVar1 < local_a) {
    FUN_1050_1a88(local_e + iVar2,local_c + iVar8,local_e,local_c);
  }
  uVar1 = (DAT_10f8_0482 >> 1) - local_e;
  uVar6 = (int)uVar1 >> 0xf;
  uVar3 = (DAT_10f8_0480 >> 1) - local_c;
  uVar7 = (int)uVar3 >> 0xf;
  if ((int)((uVar1 ^ uVar6) - uVar6) < (int)((uVar3 ^ uVar7) - uVar7)) {
    FUN_1050_0f16(0,2,iVar2,iVar8,local_e,local_c);
    uVar4 = 6;
  }
  else {
    FUN_1050_0f16(0,0,iVar2,iVar8,local_e,local_c);
    uVar4 = 4;
  }
  FUN_1050_0f16(0,uVar4,iVar2,iVar8,local_e,local_c);
  if (*(int *)(DAT_10f8_0096 * 0x24 + 0x67) != 0) {
    FUN_1050_224c(&local_16,&local_14);
  }
  FUN_1050_1ef8(local_16,local_14);
  local_6 = 1;
  if (1 < local_8) {
    do {
      iVar8 = FUN_1058_0314(10);
      if (iVar8 == 0) {
        uVar4 = 0xffff;
        piVar12 = &local_c;
        piVar11 = &local_e;
        piVar10 = &local_10;
        piVar9 = &local_12;
        uVar1 = FUN_1058_0314(100);
        FUN_1050_1f42(uVar1 < local_a,piVar9,piVar10,piVar11,piVar12,uVar4);
      }
      else {
        iVar2 = FUN_1058_0314(8);
        iVar2 = iVar2 + 4;
        piVar12 = &local_c;
        piVar11 = &local_e;
        iVar8 = iVar2;
        iVar5 = FUN_1058_0314(8);
        iVar5 = iVar5 + 4;
        iVar8 = FUN_1050_15e8(iVar5,iVar8,piVar11,piVar12);
        if (iVar8 == 0) {
          local_6 = local_6 + -1;
          local_8 = local_8 + -1;
        }
        else {
          local_10 = local_c + iVar2;
          local_12 = local_e + iVar5;
          FUN_1050_0e30(local_6,iVar5,iVar2,local_e,local_c);
          uVar1 = FUN_1058_0314(100);
          if (uVar1 < local_a) {
            FUN_1050_1a88(local_e + iVar5,local_c + iVar2,local_e,local_c);
          }
          FUN_1050_0eb2(0,iVar5,iVar2,local_e,local_c);
          FUN_1050_0f16(0,4,iVar5,iVar2,local_e,local_c);
        }
      }
      local_6 = local_6 + 1;
    } while (local_6 < local_8);
  }
  FUN_1058_04f4(0,&local_e,&local_c);
  iVar8 = (local_c * 0x40 + local_e) * 3;
  *(undefined2 *)(iVar8 + 0xce2) = CONCAT11((char)((uint)*(undefined2 *)(iVar8 + 0xce2) >> 8),0x12);
  iVar8 = DAT_10f8_0096 * 0x24;
  *(undefined1 *)(iVar8 + 0x3d92) = (undefined1)local_c;
  *(undefined1 *)(iVar8 + 0x3d93) = (undefined1)local_e;
  if (((3 < DAT_10f8_0096) && (DAT_10f8_0096 < 7)) || (10 < DAT_10f8_0096)) {
    do {
      FUN_1058_04f4(0,&local_12,&local_10);
      iVar8 = FUN_10a0_14ce(local_12,local_10,local_e,local_c);
    } while (iVar8 != 0);
    iVar8 = (local_10 * 0x40 + local_12) * 3;
    *(undefined2 *)(iVar8 + 0xce2) =
         CONCAT11((char)((uint)*(undefined2 *)(iVar8 + 0xce2) >> 8),0x12);
    iVar8 = DAT_10f8_0096 * 0x24;
    *(undefined1 *)(iVar8 + 0x3d96) = (undefined1)local_10;
    *(undefined1 *)(iVar8 + 0x3d97) = (undefined1)local_12;
  }
  if ((DAT_10f8_0096 != 6) && (DAT_10f8_0096 != 0x14)) {
    FUN_1058_04f4(0,&local_e,&local_c);
    iVar8 = (local_c * 0x40 + local_e) * 3;
    *(undefined2 *)(iVar8 + 0xce2) =
         CONCAT11((char)((uint)*(undefined2 *)(iVar8 + 0xce2) >> 8),0x13);
    iVar8 = DAT_10f8_0096 * 0x24;
    *(undefined1 *)(iVar8 + 0x3d9a) = (undefined1)local_c;
    *(undefined1 *)(iVar8 + 0x3d9b) = (undefined1)local_e;
    do {
      FUN_1058_04f4(0,&local_12,&local_10);
      iVar8 = FUN_10a0_14ce(local_12,local_10,local_e,local_c);
    } while (iVar8 != 0);
    iVar8 = (local_10 * 0x40 + local_12) * 3;
    *(undefined2 *)(iVar8 + 0xce2) =
         CONCAT11((char)((uint)*(undefined2 *)(iVar8 + 0xce2) >> 8),0x13);
    iVar8 = DAT_10f8_0096 * 0x24;
    *(undefined1 *)(iVar8 + 0x3d9e) = (undefined1)local_10;
    *(undefined1 *)(iVar8 + 0x3d9f) = (undefined1)local_12;
  }
  FUN_1050_1b90();
  FUN_1050_1dbc();
  FUN_1050_1e02();
  DAT_10f8_4eb7 = DAT_10f8_4eb7 & 0x7f;
  return;
}


