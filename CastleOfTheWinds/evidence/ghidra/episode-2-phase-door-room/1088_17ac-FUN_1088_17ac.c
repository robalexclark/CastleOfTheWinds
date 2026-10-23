// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1088:17ac; signature and types are provisional.
// Calls: []
// Callers: [FUN_1090_0caa, FUN_1028_0000, FUN_1028_07a4]

void __stdcall16far FUN_1088_17ac(int param_1,int param_2)

{
  uint *puVar1;
  byte *pbVar2;
  byte bVar3;
  bool bVar4;
  uint uVar5;
  int iVar6;
  uint *puVar7;
  uint *puVar8;
  int iVar9;
  int unaff_BP;
  int iVar10;
  undefined2 unaff_SS;
  int aiStack_60 [40];
  int local_10;
  int local_e;
  int local_c;
  int local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_e = param_2;
  local_10 = 0;
  local_8 = (param_1 + param_2 * 0x40) * 3 + 0xcf2;
  while ((*(byte *)(local_8 + 4) & 8) != 0) {
    param_1 = param_1 + 1;
    local_8 = local_8 + 3;
  }
  local_c = param_1;
  do {
    iVar6 = (local_e * 0x40 + local_c) * 3;
    puVar7 = (uint *)(iVar6 + 0xcf2);
    if ((*(byte *)(iVar6 + 0xcf3) & 8) != 0) {
      bVar4 = true;
      puVar8 = puVar7;
      do {
        *(byte *)((int)puVar8 + 1) = *(byte *)((int)puVar8 + 1) & 0xf7;
        uVar5 = (uint)(byte)*puVar8;
        if (uVar5 == 1) {
          uVar5 = CONCAT11((char)(*puVar8 >> 8),2);
LAB_1088_186c:
          *puVar8 = uVar5;
        }
        else {
          if (uVar5 == 10) {
            uVar5 = CONCAT11((char)(*puVar8 >> 8),0xb);
            goto LAB_1088_186c;
          }
          if (uVar5 == 0xd) {
            uVar5 = CONCAT11((char)(*puVar8 >> 8),0xe);
            goto LAB_1088_186c;
          }
          if ((*(byte *)(uVar5 * 4 + 0xf5) & 0x80) != 0) {
            uVar5 = CONCAT11(*(byte *)((int)puVar8 + 1),(byte)*puVar8 + 0x1b);
            goto LAB_1088_186c;
          }
        }
        *(byte *)((int)puVar8 + 1) = *(byte *)((int)puVar8 + 1) | 2;
        if ((*(byte *)((*puVar8 & 0xff) * 4 + 0xf6) & 0x3f) == 0) {
          if (bVar4) {
            *(byte *)(puVar8 + 2) = (byte)puVar8[2] | 2;
            *(byte *)((int)puVar8 + -0xbf) = *(byte *)((int)puVar8 + -0xbf) | 2;
            *(byte *)(puVar8 + -0x5e) = (byte)puVar8[-0x5e] | 2;
            *(byte *)((int)puVar8 + 0xc1) = *(byte *)((int)puVar8 + 0xc1) | 2;
            *(byte *)(puVar8 + 0x62) = (byte)puVar8[0x62] | 2;
            bVar4 = false;
          }
          *(byte *)(puVar8 + -1) = (byte)puVar8[-1] | 2;
          *(byte *)(puVar8 + -0x61) = (byte)puVar8[-0x61] | 2;
          *(byte *)(puVar8 + 0x5f) = (byte)puVar8[0x5f] | 2;
        }
        puVar7 = (uint *)((int)puVar8 + -3);
        puVar1 = puVar8 + -1;
        puVar8 = puVar7;
      } while ((*puVar1 & 8) != 0);
    }
    local_a = ((int)(puVar7 + -0x679) / 3) % 0x40;
    bVar3 = *(byte *)(iVar6 + 0xc33);
    iVar9 = iVar6 + 0xc32;
    local_6 = local_c;
    while ((bVar3 & 8) != 0) {
      local_6 = local_6 + 1;
      bVar3 = *(byte *)(iVar9 + 4);
      iVar9 = iVar9 + 3;
    }
    while ((local_a < local_6 && ((*(byte *)(iVar9 + 1) & 8) == 0))) {
      iVar9 = iVar9 + -3;
      local_6 = local_6 + -1;
    }
    iVar10 = local_10;
    if (local_a < local_6) {
      do {
        aiStack_60[iVar10 * 2] = local_e + -1;
        aiStack_60[iVar10 * 2 + 1] = local_6;
        iVar10 = iVar10 + 1;
        bVar3 = *(byte *)(iVar9 + 1);
        while ((bVar3 & 8) != 0) {
          local_6 = local_6 + -1;
          bVar3 = *(byte *)(iVar9 + -2);
          iVar9 = iVar9 + -3;
        }
        while ((local_a < local_6 && ((*(byte *)(iVar9 + 1) & 8) == 0))) {
          iVar9 = iVar9 + -3;
          local_6 = local_6 + -1;
        }
      } while (local_a < local_6);
      local_10 = iVar10;
    }
    local_6 = local_c;
    bVar3 = *(byte *)(iVar6 + 0xdb3);
    local_8 = iVar6 + 0xdb2;
    while (iVar6 = local_6, (bVar3 & 8) != 0) {
      local_6 = local_6 + 1;
      bVar3 = *(byte *)(local_8 + 4);
      local_8 = local_8 + 3;
    }
    while ((local_a < iVar6 && ((*(byte *)(local_8 + 1) & 8) == 0))) {
      local_8 = local_8 + -3;
      iVar6 = iVar6 + -1;
    }
    iVar9 = local_10;
    if (local_a < iVar6) {
      do {
        aiStack_60[iVar9 * 2] = local_e + 1;
        aiStack_60[iVar9 * 2 + 1] = iVar6;
        local_10 = iVar9 + 1;
        if ((*(byte *)(local_8 + 1) & 8) != 0) {
          iVar9 = local_8;
          do {
            iVar6 = iVar6 + -1;
            local_8 = iVar9 + -3;
            pbVar2 = (byte *)(iVar9 + -2);
            iVar9 = local_8;
          } while ((*pbVar2 & 8) != 0);
        }
        if (local_a < iVar6) {
          do {
            if ((*(byte *)(local_8 + 1) & 8) != 0) break;
            local_8 = local_8 + -3;
            iVar6 = iVar6 + -1;
          } while (local_a < iVar6);
        }
        iVar9 = local_10;
      } while (local_a < iVar6);
    }
    iVar6 = local_10 + -1;
    if (local_10 == 0) {
      return;
    }
    local_c = aiStack_60[iVar6 * 2 + 1];
    local_10 = iVar6;
    local_e = aiStack_60[iVar6 * 2];
  } while( true );
}


