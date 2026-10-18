// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1136; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1088_0000, FUN_1058_0314, FUN_1050_1546, FUN_1070_2a26, FUN_1050_1574]
// Callers: [FUN_1050_0eb2, FUN_1050_0f16]

uint __stdcall16far
FUN_1050_1136(undefined2 param_1,char param_2,undefined2 param_3,int param_4,int param_5,int param_6
             ,int param_7)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  char *pcVar5;
  int unaff_BP;
  uint *puVar6;
  uint uVar7;
  int local_16;
  int local_14;
  int local_12;
  int local_10;
  int local_e;
  uint local_c;
  int local_a;
  uint local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_14 = param_7;
  local_12 = param_6;
  FUN_1050_1546(param_2 + 4U & 7,param_4,param_5,&param_4,&param_5);
  iVar2 = FUN_1058_0314(2);
  if (iVar2 == 0) {
    iVar2 = (local_14 * 0x40 + local_12) * 3;
    *(undefined2 *)(iVar2 + 0xce2) = CONCAT11((char)((uint)*(undefined2 *)(iVar2 + 0xce2) >> 8),1);
  }
  else {
    iVar3 = FUN_1058_0314(2);
    iVar2 = (local_14 * 0x40 + local_12) * 3;
    *(undefined2 *)(iVar2 + 0xce2) =
         CONCAT11(*(undefined1 *)(iVar2 + 0xce3),(-(iVar3 == 0) & 0xf7U) + 0x19);
  }
  local_e = local_12;
  local_10 = local_14;
  FUN_1050_1546(param_3,local_12,local_14,&local_12,&local_14);
  uVar4 = local_14 * 0x40 + local_12;
  pcVar5 = (char *)(uVar4 * 3 + 0xce2);
  if (*pcVar5 == '\x01') {
    local_c = 1;
  }
  else {
    *(uint *)pcVar5 = CONCAT11((char)((uint)*(undefined2 *)pcVar5 >> 8),1);
    uVar4 = FUN_1050_1574((char)param_3 + 4U & 7,local_12,local_14);
    local_c = uVar4;
  }
  iVar2 = param_5 - local_14;
  iVar3 = param_4 - local_12;
  uVar7 = local_8;
  if ((iVar3 != 0) && (iVar2 != 0)) {
    if (iVar3 < 1) {
      if (iVar2 < 1) {
        local_8 = 7;
      }
      else {
        local_8 = 5;
      }
    }
    else if (iVar2 < 1) {
      local_8 = 1;
    }
    else {
      local_8 = 3;
    }
    while (((local_c == 0 && (uVar7 = local_8, iVar3 != 0)) && (iVar2 != 0))) {
      local_10 = local_14;
      local_e = local_12;
      FUN_1050_1546(local_8,local_12,local_14,&local_12,&local_14);
      iVar2 = (local_14 * 0x40 + local_12) * 3;
      pcVar5 = (char *)(iVar2 + 0xce2);
      if (*pcVar5 == '\x01') {
        local_c = 1;
      }
      else {
        *(uint *)pcVar5 = CONCAT11((char)((uint)*(undefined2 *)pcVar5 >> 8),1);
        local_c = FUN_1050_1574(0xffff,local_12,local_14);
      }
      if (local_8 == 1) {
        *(uint *)(char *)(iVar2 + 0xcdf) =
             CONCAT11(*(undefined1 *)(iVar2 + 0xce0),
                      (-(*(char *)(iVar2 + 0xcdf) == '\0') & 0x25U) + 1);
        puVar6 = (uint *)(iVar2 + 0xda2);
        bVar1 = -((char)*puVar6 == '\0') & 0x28;
LAB_1050_1383:
        uVar4 = CONCAT11(*(char *)((int)puVar6 + 1),bVar1 + 1);
        *puVar6 = uVar4;
      }
      else {
        if (local_8 == 3) {
          *(uint *)(char *)(iVar2 + 0xcdf) =
               CONCAT11(*(undefined1 *)(iVar2 + 0xce0),
                        (-(*(char *)(iVar2 + 0xcdf) == '\0') & 0x27U) + 1);
          puVar6 = (uint *)(iVar2 + 0xc22);
          bVar1 = -((char)*puVar6 == '\0') & 0x26;
          goto LAB_1050_1383;
        }
        if (local_8 == 5) {
          *(uint *)(char *)(iVar2 + 0xce5) =
               CONCAT11(*(undefined1 *)(iVar2 + 0xce6),
                        (-(*(char *)(iVar2 + 0xce5) == '\0') & 0x28U) + 1);
          puVar6 = (uint *)(iVar2 + 0xc22);
          bVar1 = -((char)*puVar6 == '\0') & 0x25;
          goto LAB_1050_1383;
        }
        uVar4 = local_8 - 7;
        if (uVar4 == 0) {
          *(uint *)(char *)(iVar2 + 0xce5) =
               CONCAT11(*(undefined1 *)(iVar2 + 0xce6),
                        (-(*(char *)(iVar2 + 0xce5) == '\0') & 0x26U) + 1);
          puVar6 = (uint *)(iVar2 + 0xda2);
          bVar1 = -((char)*puVar6 == '\0') & 0x27;
          goto LAB_1050_1383;
        }
      }
      iVar3 = param_4 - local_12;
      uVar7 = local_8;
      iVar2 = param_5 - local_14;
    }
  }
  local_8 = uVar7;
  uVar7 = local_c;
  local_6 = iVar2;
  if ((local_c == 0) && ((iVar3 != 0 || (iVar2 != 0)))) {
    if (iVar3 == 0) {
      if (iVar2 < 1) {
        local_a = 0;
      }
      else {
        local_a = 4;
      }
    }
    else if (iVar3 < 1) {
      local_a = 6;
    }
    else {
      local_a = 2;
    }
    uVar4 = (local_a + 4U) / 8;
    local_8 = (local_a + 4U) % 8;
    do {
      if ((iVar3 == 0) && (iVar2 == 0)) break;
      local_e = local_12;
      local_10 = local_14;
      FUN_1050_1546(local_a,local_12,local_14,&local_12,&local_14);
      uVar4 = local_14 * 0x40 + local_12;
      pcVar5 = (char *)(uVar4 * 3 + 0xce2);
      if (*pcVar5 == '\x01') {
        uVar7 = 1;
      }
      else {
        *(uint *)pcVar5 = CONCAT11((char)((uint)*(undefined2 *)pcVar5 >> 8),1);
        uVar4 = FUN_1050_1574(local_8,local_12,local_14);
        uVar7 = uVar4;
      }
      iVar2 = param_5 - local_14;
      iVar3 = param_4 - local_12;
    } while (uVar7 == 0);
  }
  local_c = uVar7;
  if (local_c == 0) {
    iVar3 = FUN_1058_0314(2);
    iVar2 = (local_14 * 0x40 + local_12) * 3;
    *(undefined2 *)(iVar2 + 0xce2) =
         CONCAT11(*(undefined1 *)(iVar2 + 0xce3),(-(iVar3 == 0) & 0xf1U) + 0x10);
    uVar4 = FUN_1058_0314(3);
    if (uVar4 == 0) {
      iVar2 = (local_10 * 0x40 + local_e) * 3;
      local_6 = FUN_1070_2a26(0,0x18,0x50a,0x10f8,*(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88));
      if ((local_6 == 0xb) && ((DAT_10f8_0096 == 6 || (DAT_10f8_0096 == 0x14)))) {
        local_6 = 3;
      }
      uVar4 = FUN_1088_0000(&local_16);
      *(undefined1 *)(iVar2 + 0xce4) = (char)uVar4;
      if (local_16 != 0) {
        *(undefined2 *)(iVar2 + 0xce2) =
             CONCAT11((char)((uint)*(undefined2 *)(iVar2 + 0xce2) >> 8),0x22);
        *(byte *)(iVar2 + 0xce3) = *(byte *)(iVar2 + 0xce3) | 0x11;
        iVar2 = LOCALLOCK(0x1088,local_16);
        *(uint *)(iVar2 + 4) = *(uint *)(iVar2 + 4) ^ (*(byte *)(iVar2 + 4) ^ (byte)local_6) & 0x7f;
        uVar4 = LOCALUNLOCK(0x2cf0,local_16);
      }
    }
  }
  return uVar4;
}


