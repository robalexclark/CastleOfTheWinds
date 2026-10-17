// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:19ea; signature and types are provisional.
// Calls: []
// Callers: [FUN_10a8_0caa]

void __stdcall16far FUN_10a0_19ea(int param_1,int param_2)

{
  byte *pbVar1;
  byte bVar2;
  uint uVar3;
  undefined2 uVar4;
  int iVar5;
  int iVar6;
  int unaff_BP;
  int iVar7;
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
  uStack_4 = 0x10f8;
  local_e = param_2;
  local_10 = 0;
  local_8 = (param_1 + param_2 * 0x40) * 3 + 0xce2;
  while (((*(byte *)(local_8 + 4) & 0x20) != 0 && ((*(byte *)(local_8 + 4) & 4) == 0))) {
    param_1 = param_1 + 1;
    local_8 = local_8 + 3;
  }
  local_c = param_1;
  do {
    iVar5 = (local_e * 0x40 + local_c) * 3;
    bVar2 = *(byte *)(iVar5 + 0xce3);
    pbVar1 = (byte *)(iVar5 + 0xce2);
    while (((bVar2 & 0x20) != 0 && ((pbVar1[1] & 4) == 0))) {
      pbVar1[1] = pbVar1[1] | 4;
      uVar3 = (uint)*pbVar1;
      if (uVar3 == 1) {
        uVar4 = CONCAT11((char)((uint)*(undefined2 *)pbVar1 >> 8),2);
LAB_10a0_1a9c:
        *(undefined2 *)pbVar1 = uVar4;
      }
      else {
        if (uVar3 == 10) {
          uVar4 = CONCAT11((char)((uint)*(undefined2 *)pbVar1 >> 8),0xb);
          goto LAB_10a0_1a9c;
        }
        if ((*(byte *)(uVar3 * 4 + 0x10d) & 0x80) != 0) {
          uVar4 = CONCAT11(pbVar1[1],*pbVar1 + 0x1b);
          goto LAB_10a0_1a9c;
        }
      }
      pbVar1[1] = pbVar1[1] | 8;
      bVar2 = pbVar1[-2];
      pbVar1 = pbVar1 + -3;
    }
    local_a = ((int)(pbVar1 + -0xce2) / 3) % 0x40;
    bVar2 = *(byte *)(iVar5 + 0xc23);
    iVar6 = iVar5 + 0xc22;
    local_6 = local_c;
    while (((bVar2 & 0x20) != 0 && ((*(byte *)(iVar6 + 1) & 4) == 0))) {
      local_6 = local_6 + 1;
      bVar2 = *(byte *)(iVar6 + 4);
      iVar6 = iVar6 + 3;
    }
    while ((local_a < local_6 &&
           (((*(byte *)(iVar6 + 1) & 0x20) == 0 || ((*(byte *)(iVar6 + 1) & 4) != 0))))) {
      iVar6 = iVar6 + -3;
      local_6 = local_6 + -1;
    }
    iVar7 = local_10;
    if (local_a < local_6) {
      do {
        aiStack_60[iVar7 * 2] = local_e + -1;
        aiStack_60[iVar7 * 2 + 1] = local_6;
        iVar7 = iVar7 + 1;
        bVar2 = *(byte *)(iVar6 + 1);
        while (((bVar2 & 0x20) != 0 && ((*(byte *)(iVar6 + 1) & 4) == 0))) {
          local_6 = local_6 + -1;
          bVar2 = *(byte *)(iVar6 + -2);
          iVar6 = iVar6 + -3;
        }
        while ((local_a < local_6 &&
               (((*(byte *)(iVar6 + 1) & 0x20) == 0 || ((*(byte *)(iVar6 + 1) & 4) != 0))))) {
          iVar6 = iVar6 + -3;
          local_6 = local_6 + -1;
        }
      } while (local_a < local_6);
      local_10 = iVar7;
    }
    local_6 = local_c;
    bVar2 = *(byte *)(iVar5 + 0xda3);
    local_8 = iVar5 + 0xda2;
    iVar5 = local_c;
    while (((bVar2 & 0x20) != 0 && ((*(byte *)(local_8 + 1) & 4) == 0))) {
      iVar5 = iVar5 + 1;
      bVar2 = *(byte *)(local_8 + 4);
      local_8 = local_8 + 3;
    }
    while ((local_a < iVar5 &&
           (((*(byte *)(local_8 + 1) & 0x20) == 0 || ((*(byte *)(local_8 + 1) & 4) != 0))))) {
      local_8 = local_8 + -3;
      iVar5 = iVar5 + -1;
    }
    iVar6 = local_10;
    if (local_a < iVar5) {
      do {
        aiStack_60[iVar6 * 2] = local_e + 1;
        aiStack_60[iVar6 * 2 + 1] = iVar5;
        local_10 = iVar6 + 1;
        if ((*(byte *)(local_8 + 1) & 0x20) != 0) {
          iVar6 = local_8;
          do {
            local_8 = iVar6;
            if ((*(byte *)(iVar6 + 1) & 4) != 0) break;
            iVar5 = iVar5 + -1;
            local_8 = iVar6 + -3;
            pbVar1 = (byte *)(iVar6 + -2);
            iVar6 = local_8;
          } while ((*pbVar1 & 0x20) != 0);
        }
        if (local_a < iVar5) {
          do {
            if (((*(byte *)(local_8 + 1) & 0x20) != 0) && ((*(byte *)(local_8 + 1) & 4) == 0))
            break;
            local_8 = local_8 + -3;
            iVar5 = iVar5 + -1;
          } while (local_a < iVar5);
        }
        iVar6 = local_10;
      } while (local_a < iVar5);
    }
    iVar5 = local_10 + -1;
    if (local_10 == 0) {
      return;
    }
    local_c = aiStack_60[iVar5 * 2 + 1];
    local_10 = iVar5;
    local_e = aiStack_60[iVar5 * 2];
  } while( true );
}


