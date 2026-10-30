// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:21c4; signature and types are provisional.
// Calls: [FUN_1038_10cc, KERNEL::LOCALLOCK, FUN_1038_17fc, FUN_1038_22ee, FUN_10a0_07aa, FUN_1038_1130, KERNEL::LOCALUNLOCK, FUN_1040_1faa, FUN_1040_031a, FUN_10a0_0000]
// Callers: [FUN_1038_0c6c, FUN_1038_24ce]

undefined2 __stdcall16far
FUN_1038_21c4(undefined2 param_1,int *param_2,int *param_3,int *param_4,int *param_5,int param_6)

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
  uStack_4 = 0x10d8;
  local_e = 1;
  if (param_6 == -1) {
    uVar1 = *(int *)(DAT_10d8_0096 * 0x24 + 0x3d98) * 2;
    param_6 = FUN_1040_031a((uVar1 - 0x12 & -(uint)(uVar1 < 0x12)) + 0x12);
  }
  local_6 = FUN_10a0_0000(param_6);
  if (local_6 == 0) {
    local_e = 0;
  }
  else {
    puVar2 = (undefined1 *)LOCALLOCK(0x10a0,local_6);
    iVar5 = 0x32f0;
    uVar4 = 0x10a0;
    local_c = FUN_10a0_07aa(*puVar2);
    if (local_c == 0) {
      local_e = 0;
    }
    else {
      local_10 = puVar2;
      pbVar3 = (byte *)LOCALLOCK(0x10a0,local_c);
      local_8 = (uint)*pbVar3;
      local_a = (uint)pbVar3[1];
      iVar5 = FUN_1038_17fc(local_a,local_8,&local_14,&local_12);
      if (iVar5 == 0) {
        local_e = 0;
      }
      else {
        FUN_1038_22ee(param_1,local_14,local_12,pbVar3,local_10);
        FUN_1038_10cc(pbVar3,local_a,local_8,local_14,local_12);
        FUN_1038_1130(pbVar3,4,local_a,local_8,local_14,local_12);
        *param_5 = local_12;
        *param_4 = local_14;
        *param_3 = local_12 + local_8;
        *param_2 = local_a + local_14;
      }
      iVar5 = local_c;
      LOCALUNLOCK(0x32f0,local_c);
      uVar4 = 0x1040;
      FUN_1040_1faa(local_c);
    }
    LOCALUNLOCK(uVar4,local_6,iVar5);
    FUN_1040_1faa(local_6);
  }
  return local_e;
}


