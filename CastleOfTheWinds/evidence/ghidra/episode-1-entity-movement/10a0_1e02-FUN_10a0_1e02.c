// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a0:1e02; signature and types are provisional.
// Calls: [FUN_1058_1f08, FUN_1010_0a70, GDI::BITBLT, FUN_1010_0b0a, USER::DRAWICON, FUN_10a8_1cb4, FUN_1058_1e92]
// Callers: [FUN_10a8_1602, FUN_10a0_1cc2]

void __stdcall16far
FUN_10a0_1e02(uint param_1,uint param_2,uint param_3,uint param_4,undefined2 param_5,int param_6)

{
  uint uVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  int unaff_BP;
  int iVar6;
  undefined2 uVar7;
  undefined2 unaff_SS;
  undefined4 uVar8;
  uint uVar9;
  int local_26 [4];
  int local_1e;
  int local_1c;
  uint local_1a;
  int local_18;
  uint local_16;
  int local_14;
  uint local_12;
  uint local_10;
  uint local_e;
  int local_c;
  int local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_1a = 0;
  local_16 = 1;
  local_1e = 1;
  if (DAT_10f8_00b6 == 0) {
    return;
  }
  local_26[0] = FUN_1058_1e92(param_6);
  uVar7 = 0x1058;
  local_26[1] = FUN_1058_1e92(param_6);
  if ((param_2 == param_4) && (param_1 == param_3)) {
    return;
  }
  local_8 = param_4;
  local_e = param_2 - param_4;
  local_10 = param_1 - param_3;
  local_14 = (param_3 - DAT_10f8_3d84) * 0x20;
  local_26[2] = local_14;
  uVar4 = (param_4 - DAT_10f8_4be8) * 0x20;
  local_6 = uVar4;
  local_12 = uVar4;
  if ((int)((local_e ^ (int)local_e >> 0xf) - ((int)local_e >> 0xf)) <
      (int)((local_10 ^ (int)local_10 >> 0xf) - ((int)local_10 >> 0xf))) {
    if ((int)local_10 < 1) {
      iVar5 = -1;
      local_18 = -0x20;
    }
    else {
      iVar5 = 1;
      local_18 = 0x20;
    }
    local_a = local_e * 0x20;
    iVar6 = local_14 + local_18;
    local_14 = iVar6;
    uVar9 = local_10;
    uVar1 = local_26[3];
    iVar2 = local_1c;
    local_26[3] = param_3 + iVar5;
    while (local_1c = iVar5, local_10 = uVar9, local_26[3] != param_1) {
      iVar5 = (int)uVar9 >> 0xf;
      local_8 = uVar4;
      uVar8 = FUN_1010_0b0a(local_26[3] - param_3,-(uint)((uint)local_26[3] < param_3),local_a,
                            local_a >> 0xf);
      iVar5 = FUN_1010_0a70(uVar8,uVar9,iVar5);
      uVar4 = iVar5 + local_12;
      BITBLT(0x1010,0x20,0xcc,uVar4,iVar6,param_6,0x20,0x20,0,0);
      DRAWICON(0x2cf0,param_5,uVar4,iVar6);
      if (local_1e == 0) {
        BITBLT(0x2cf0,0x20,0xcc,0,0,local_26[local_16],0x20,0x20,local_8,iVar6 - local_18);
      }
      else {
        local_1e = 0;
      }
      local_1a = local_1a ^ 1;
      local_16 = local_16 ^ 1;
      uVar7 = 0x10a8;
      FUN_10a8_1cb4(10);
      iVar6 = iVar6 + local_18;
      local_26[3] = local_26[3] + local_1c;
      iVar5 = local_1c;
      uVar9 = local_10;
      uVar1 = local_26[3];
      iVar2 = local_1c;
    }
    local_26[3] = uVar1;
    local_1c = iVar2;
    if (local_1e != 0) goto LAB_10a0_20d5;
    param_6 = iVar6 - local_18;
  }
  else {
    if ((int)local_e < 1) {
      iVar5 = -1;
      local_18 = -0x20;
    }
    else {
      iVar5 = 1;
      local_18 = 0x20;
    }
    local_c = local_10 * 0x20;
    uVar4 = uVar4 + local_18;
    local_6 = uVar4;
    local_8 = param_4 + iVar5;
    iVar3 = local_14;
    uVar9 = local_e;
    iVar6 = local_1c;
    iVar2 = local_a;
    while (local_1c = iVar5, local_a = iVar3, local_e = uVar9, local_8 != param_2) {
      iVar5 = (int)uVar9 >> 0xf;
      uVar8 = FUN_1010_0b0a(local_8 - param_4,-(uint)(local_8 < param_4),local_c,local_c >> 0xf);
      iVar3 = FUN_1010_0a70(uVar8,uVar9,iVar5);
      iVar3 = iVar3 + local_26[2];
      BITBLT(0x1010,0x20,0xcc,uVar4,iVar3,param_6,0x20,0x20,0,0);
      DRAWICON(0x2cf0,param_5,uVar4,iVar3);
      if (local_1e == 0) {
        BITBLT(0x2cf0,0x20,0xcc,0,0,local_26[local_16],0x20,0x20,uVar4 - local_18,local_a);
      }
      else {
        local_1e = 0;
      }
      local_1a = local_1a ^ 1;
      local_16 = local_16 ^ 1;
      uVar7 = 0x10a8;
      FUN_10a8_1cb4(10);
      uVar4 = uVar4 + local_18;
      local_8 = local_8 + local_1c;
      iVar5 = local_1c;
      uVar9 = local_e;
      iVar6 = local_1c;
      iVar2 = local_a;
    }
    local_1c = iVar6;
    local_a = iVar2;
    if (local_1e != 0) goto LAB_10a0_20d5;
    uVar4 = uVar4 - local_18;
  }
  BITBLT(uVar7,0x20,0xcc,0,0,local_26[local_16],0x20,0x20,uVar4,param_6);
LAB_10a0_20d5:
  FUN_1058_1f08(local_26[0]);
  FUN_1058_1f08(local_26[1]);
  return;
}


