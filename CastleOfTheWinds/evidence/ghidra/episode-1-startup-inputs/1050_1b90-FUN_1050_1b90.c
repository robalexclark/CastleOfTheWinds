// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1b90; signature and types are provisional.
// Calls: [FUN_1068_07c2, KERNEL::LOCALLOCK, FUN_1068_00a8, FUN_1058_04f4, KERNEL::LOCALUNLOCK, FUN_1068_0066, FUN_1088_0000, FUN_1068_00f0, FUN_1068_0162]
// Callers: [FUN_1050_0a3a]

void __cdecl16far FUN_1050_1b90(void)

{
  byte bVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  int iVar6;
  byte *pbVar7;
  int unaff_BP;
  undefined2 uVar8;
  int local_10;
  int local_e;
  int local_c;
  int local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_a = *(int *)(DAT_10f8_0096 * 0x24 + 0x3d88);
  uVar2 = (local_a - DAT_10f8_4c60) + 5;
  uVar5 = 0xc - DAT_10f8_4c60;
  uVar5 = (uVar2 - uVar5 & ~-(uint)(uVar2 < uVar5)) + uVar5;
  iVar6 = 0xb - DAT_10f8_4c60;
  uVar2 = iVar6 * 2;
  local_8 = (uVar5 + iVar6 * -2 & -(uint)(uVar5 < uVar2)) + uVar2;
  local_6 = 0;
  if (0 < (int)((uVar5 + iVar6 * -2 & -(uint)(uVar5 < uVar2)) + uVar2)) {
    do {
      uVar8 = 0x1058;
      iVar6 = FUN_1058_04f4(2,&local_10,&local_e);
      if (iVar6 == 0) {
        return;
      }
      pbVar7 = (byte *)((local_e * 0x40 + local_10) * 3 + 0xce4);
      if (*pbVar7 == 0) {
        uVar8 = 0x1088;
        bVar1 = FUN_1088_0000(&local_c);
        *pbVar7 = bVar1;
      }
      else {
        local_c = ((undefined2 *)&DAT_10f8_4960)[*pbVar7];
      }
      if (local_c != 0) {
        iVar3 = LOCALLOCK(uVar8,local_c);
        iVar6 = FUN_1068_00a8();
        *(int *)(iVar3 + 2) = iVar6;
        if (iVar6 != 0) {
          iVar6 = FUN_1068_07c2(0x20,0,0,local_a);
          if (iVar6 == 0) goto LAB_1050_1d9c;
          iVar4 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar3 + 2),iVar6);
          if (iVar4 == 0) goto LAB_1050_1d96;
        }
        LOCALUNLOCK(0x1068,local_c);
      }
      local_6 = local_6 + 1;
    } while (local_6 < local_8);
  }
  if ((2 < DAT_10f8_0096) && (DAT_10f8_0096 < 7)) {
    local_6 = 0;
    uVar2 = ((5U - DAT_10f8_4c60) + local_a * -2 &
            ~-(uint)(5U - DAT_10f8_4c60 < (uint)(local_a * 2))) + local_a * 2;
    local_8 = (uVar2 - 0xf & -(uint)(uVar2 < 0xf)) + 0xf;
    if (0 < local_8) {
      do {
        uVar8 = 0x1058;
        iVar6 = FUN_1058_04f4(2,&local_10,&local_e);
        if (iVar6 == 0) {
          return;
        }
        pbVar7 = (byte *)((local_e * 0x40 + local_10) * 3 + 0xce4);
        if (*pbVar7 == 0) {
          uVar8 = 0x1088;
          bVar1 = FUN_1088_0000(&local_c);
          *pbVar7 = bVar1;
        }
        else {
          local_c = ((undefined2 *)&DAT_10f8_4960)[*pbVar7];
        }
        if (local_c != 0) {
          iVar3 = LOCALLOCK(uVar8,local_c);
          iVar6 = FUN_1068_00a8();
          *(int *)(iVar3 + 2) = iVar6;
          if (iVar6 != 0) {
            iVar6 = FUN_1068_07c2(0,0,0x12,local_a);
            if (iVar6 == 0) goto LAB_1050_1d9c;
            iVar4 = FUN_1068_0162(0,0xffff,*(undefined2 *)(iVar3 + 2),iVar6);
            if (iVar4 == 0) goto LAB_1050_1d96;
          }
          LOCALUNLOCK(0x1068,local_c);
        }
        local_6 = local_6 + 1;
      } while (local_6 < local_8);
    }
  }
  return;
LAB_1050_1d96:
  FUN_1068_0066(iVar6);
LAB_1050_1d9c:
  FUN_1068_00f0(*(undefined2 *)(iVar3 + 2));
  *(undefined2 *)(iVar3 + 2) = 0;
  LOCALUNLOCK(0x1068,local_c);
  return;
}


