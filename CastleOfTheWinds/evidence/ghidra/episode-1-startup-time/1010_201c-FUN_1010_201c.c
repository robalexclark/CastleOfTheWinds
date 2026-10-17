// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:201c; signature and types are provisional.
// Calls: [FUN_1010_0b0a, FUN_1010_279a, FUN_1010_28ba]
// Callers: [FUN_1010_0846]

int __cdecl16far
FUN_1010_201c(int param_1,int param_2,uint param_3,uint param_4,uint param_5,int param_6)

{
  uint uVar1;
  int iVar2;
  int unaff_BP;
  uint uVar3;
  int iVar4;
  undefined4 uVar5;
  undefined2 uVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  undefined2 uVar9;
  int local_1a;
  undefined1 local_16 [4];
  uint local_12;
  int local_e;
  uint local_c;
  int local_8;
  undefined2 local_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  local_4 = 0x10f8;
  iVar4 = *(int *)(param_2 * 2 + 0x9ac);
  uVar3 = param_1 + 0x50;
  if (((uVar3 & 3) == 0) && (2 < param_2)) {
    iVar4 = iVar4 + 1;
  }
  FUN_1010_279a();
  uVar9 = 0;
  uVar8 = 0x3c;
  uVar7 = 0;
  uVar6 = 0x3c;
  uVar1 = param_1 + 0x4f >> 2;
  uVar5 = FUN_1010_0b0a((long)(int)uVar3 * 0x16d +
                        CONCAT22((param_1 + 0x4f >> 0xf) + ((int)param_3 >> 0xf) +
                                 (uint)CARRY2(uVar1,param_3),uVar1 + param_3) + (long)iVar4 + 1,0x18
                        ,0);
  uVar5 = FUN_1010_0b0a((uint)uVar5 + param_4,
                        (int)((ulong)uVar5 >> 0x10) + ((int)param_4 >> 0xf) +
                        (uint)CARRY2((uint)uVar5,param_4),uVar6,uVar7);
  iVar2 = FUN_1010_0b0a((uint)uVar5 + param_5,
                        (int)((ulong)uVar5 >> 0x10) + ((int)param_5 >> 0xf) +
                        (uint)CARRY2((uint)uVar5,param_5),uVar8,uVar9);
  local_1a = iVar2 + param_6 + DAT_10f8_09cc;
  local_8 = param_3 + iVar4;
  local_e = param_2 + -1;
  local_12 = param_4;
  if (DAT_10f8_09d0 != 0) {
    local_c = uVar3;
    iVar4 = FUN_1010_28ba(local_16);
    if (iVar4 != 0) {
      local_1a = local_1a + -0xe10;
    }
  }
  return local_1a;
}


