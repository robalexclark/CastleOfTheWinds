// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1f42; signature and types are provisional.
// Calls: [FUN_1050_0eb2, FUN_1050_15e8, FUN_1058_1fac, KERNEL::LOCALLOCK, FUN_1050_206c, FUN_10b8_0000, KERNEL::LOCALUNLOCK, FUN_10b8_071a, FUN_1050_0f16, FUN_1058_0314]
// Callers: [FUN_1050_0a3a, FUN_1050_224c]

undefined2 __stdcall16far
FUN_1050_1f42(undefined2 param_1,int *param_2,int *param_3,int *param_4,int *param_5,int param_6)

{
  uint uVar1;
  undefined1 *puVar2;
  byte *pbVar3;
  int unaff_BP;
  undefined2 uVar4;
  int iVar5;
  int local_14;
  int local_12;
  undefined1 *local_10;
  undefined2 local_e;
  int local_c;
  uint local_a;
  uint local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_e = 1;
  if (param_6 == -1) {
    uVar1 = *(int *)(DAT_10f8_0096 * 0x24 + 0x3d88) * 2;
    param_6 = FUN_1058_0314((uVar1 - 0x12 & -(uint)(uVar1 < 0x12)) + 0x12);
  }
  local_6 = FUN_10b8_0000(param_6);
  if (local_6 == 0) {
    local_e = 0;
  }
  else {
    puVar2 = (undefined1 *)LOCALLOCK(0x10b8,local_6);
    iVar5 = 0x2cf0;
    uVar4 = 0x10b8;
    local_c = FUN_10b8_071a(*puVar2);
    if (local_c == 0) {
      local_e = 0;
    }
    else {
      local_10 = puVar2;
      pbVar3 = (byte *)LOCALLOCK(0x10b8,local_c);
      local_8 = (uint)*pbVar3;
      local_a = (uint)pbVar3[1];
      iVar5 = FUN_1050_15e8(local_a,local_8,&local_14,&local_12);
      if (iVar5 == 0) {
        local_e = 0;
      }
      else {
        FUN_1050_206c(param_1,local_14,local_12,pbVar3,local_10);
        FUN_1050_0eb2(pbVar3,local_a,local_8,local_14,local_12);
        FUN_1050_0f16(pbVar3,4,local_a,local_8,local_14,local_12);
        *param_5 = local_12;
        *param_4 = local_14;
        *param_3 = local_8 + local_12;
        *param_2 = local_a + local_14;
      }
      iVar5 = local_c;
      LOCALUNLOCK(0x2cf0,local_c);
      uVar4 = 0x1058;
      FUN_1058_1fac(local_c);
    }
    LOCALUNLOCK(uVar4,local_6,iVar5);
    FUN_1058_1fac(local_6);
  }
  return local_e;
}


