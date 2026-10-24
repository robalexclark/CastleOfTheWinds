// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:22ee; signature and types are provisional.
// Calls: [FUN_1070_0000, FUN_1088_2290, FUN_1088_2228, FUN_1088_22b6, FUN_1040_031a]
// Callers: [FUN_1038_21c4]

void __stdcall16far FUN_1038_22ee(int param_1,int param_2,int param_3,byte *param_4,int param_5)

{
  uint *puVar1;
  uint uVar2;
  undefined1 uVar3;
  int iVar4;
  int iVar5;
  char *pcVar6;
  int unaff_BP;
  byte *pbVar7;
  char *pcVar8;
  undefined2 *puVar9;
  int *local_16;
  undefined2 local_14;
  uint local_12;
  undefined2 local_10;
  uint local_e;
  byte *local_c;
  undefined2 *local_a;
  uint local_8;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_c = param_4 + 0xc;
  local_14 = 0;
  if (*param_4 != 0) {
    local_a = (undefined2 *)((param_3 * 0x40 + param_2) * 3 + 0xcf2);
    local_12 = (uint)param_4[1];
    local_e = (uint)*param_4;
    do {
      local_10 = 0;
      if (local_12 != 0) {
        local_8 = local_12;
        local_6 = local_a;
        pbVar7 = local_c;
        puVar9 = local_a;
        do {
          if ((param_1 != 0) &&
             ((iVar4 = FUN_1088_2228(*pbVar7), iVar4 == 2 ||
              (iVar4 = FUN_1088_22b6(*pbVar7), iVar4 != 0)))) {
            *(byte *)((int)puVar9 + 1) = *(byte *)((int)puVar9 + 1) | 0xc;
          }
          if (*pbVar7 != 0) {
            *(byte *)((int)puVar9 + 1) = *(byte *)((int)puVar9 + 1) | 0x20;
          }
          *puVar9 = CONCAT11(*(undefined1 *)((int)puVar9 + 1),*pbVar7);
          pbVar7 = pbVar7 + 1;
          puVar9 = (undefined2 *)((int)puVar9 + 3);
          local_8 = local_8 - 1;
        } while (local_8 != 0);
        local_8 = 0;
        local_c = pbVar7;
      }
      local_a = local_a + 0x60;
      local_e = local_e - 1;
    } while (local_e != 0);
  }
  pcVar8 = (char *)(param_5 + 1);
  local_a = (undefined2 *)0x4;
  do {
    if (*pcVar8 != -1) {
      iVar4 = ((*pcVar8 + param_3) * 0x40 + (int)pcVar8[1] + param_2) * 3;
      pcVar6 = (char *)(iVar4 + 0xcf2);
      *(uint *)pcVar6 = CONCAT11(*(undefined1 *)(iVar4 + 0xcf3),pcVar8[2]);
      local_c = *(byte **)(pcVar8 + 4);
      if ((local_c != (byte *)0x0) || (pcVar8[3] != '\0')) {
        uVar3 = FUN_1070_0000(&local_16);
        *(undefined1 *)(iVar4 + 0xcf4) = uVar3;
        if (pcVar8[3] == '\0') {
          if (local_c == (byte *)0xff) {
            local_8 = FUN_1088_2290(*pcVar6);
            if (local_8 == 5) {
              uVar2 = *(uint *)(DAT_10d8_0096 * 0x24 + 0x3d98);
              iVar5 = (uVar2 - 0x17 & -(uint)(uVar2 < 0x17)) + 0x17;
            }
            else {
              if (local_8 != 9) goto LAB_1038_2499;
              uVar2 = *(uint *)(DAT_10d8_0096 * 0x24 + 0x3d98);
              iVar5 = (uVar2 - 0x1b & -(uint)(uVar2 < 0x1b)) + 0x1b;
            }
            iVar5 = FUN_1040_031a(iVar5 + -1);
            local_c = (byte *)(iVar5 + 1);
          }
        }
        else {
          *(uint *)(*local_16 + 4) =
               (uint)(byte)(pcVar8[3] << 2) << 8 ^ *(uint *)(*local_16 + 4) & 0x3ff;
          if (pcVar8[3] == '\x10') {
            *(int *)(*local_16 + 6) = (int)local_c;
            local_c = (byte *)0x0;
          }
        }
LAB_1038_2499:
        puVar1 = (uint *)(*local_16 + 4);
        *puVar1 = *puVar1 ^ (*(byte *)(*local_16 + 4) ^ (byte)local_c) & 0x7f;
        *(byte *)(iVar4 + 0xcf3) = *(byte *)(iVar4 + 0xcf3) | 1;
        if (*pcVar6 == '\"') {
          *(byte *)(iVar4 + 0xcf3) = *(byte *)(iVar4 + 0xcf3) | 0x10;
        }
      }
    }
    pcVar8 = pcVar8 + 6;
    local_a = (undefined2 *)((int)local_a + -1);
    if (local_a == (undefined2 *)0x0) {
      return;
    }
  } while( true );
}


