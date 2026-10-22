// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:1a82; signature and types are provisional.
// Calls: [FUN_10b0_191c, FUN_1058_1f58, FUN_1010_0522, KERNEL::LOCALUNLOCK, FUN_1058_1fac, FUN_1010_01fa, KERNEL::LOCALLOCK, FUN_10b0_1ba0]
// Callers: [FUN_10b0_191c]

int __stdcall16far FUN_10b0_1a82(undefined2 param_1,undefined2 param_2)

{
  undefined2 *puVar1;
  undefined2 *puVar2;
  int iVar3;
  uint uVar4;
  int unaff_BP;
  undefined2 *puVar5;
  undefined2 *puVar6;
  undefined2 uVar7;
  undefined2 local_1e [4];
  byte local_15;
  uint local_14;
  int local_8;
  undefined2 *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar3 = FUN_1010_01fa(local_1e,0x16,1,param_2);
  if (iVar3 != 1) {
    return 0;
  }
  if ((local_15 & 0x80) != 0) {
    FUN_1010_0522(param_2,0xffea,0xffff,1);
    iVar3 = FUN_10b0_191c(param_1,param_2);
    return iVar3;
  }
  iVar3 = 0x16;
  local_14 = local_14 ^ (byte)((byte)(local_14 << 4) ^ (byte)local_14) & 0xf0;
  if (1 < (local_14 & 0xf)) {
    iVar3 = (local_14 & 0xf) * 10 + 0xc;
  }
  local_8 = FUN_1058_1f58(iVar3,0x42);
  if (local_8 == 0) {
    return 0;
  }
  uVar7 = 0x2cf0;
  local_6 = (undefined2 *)LOCALLOCK(0x1058,local_8);
  puVar5 = local_1e;
  puVar6 = local_6;
  for (iVar3 = 0xb; iVar3 != 0; iVar3 = iVar3 + -1) {
    puVar2 = puVar6;
    puVar6 = puVar6 + 1;
    puVar1 = puVar5;
    puVar5 = puVar5 + 1;
    *puVar2 = *puVar1;
  }
  uVar4 = local_14 & 0xf;
  if (1 < (local_14 & 0xf)) {
    uVar7 = 0x1010;
    iVar3 = FUN_1010_01fa(local_6 + 0xb,10,uVar4 - 1,param_2);
    if (iVar3 - uVar4 != -1) goto LAB_10b0_1b75;
  }
  if (local_6[3] != 0) {
    iVar3 = FUN_10b0_1ba0(param_2);
    local_6[3] = iVar3;
    if (iVar3 == 0) {
LAB_10b0_1b75:
      LOCALUNLOCK(uVar7,local_8);
      FUN_1058_1fac(local_8);
      return 0;
    }
  }
  LOCALUNLOCK(uVar7,local_8);
  return local_8;
}


