// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:1cb4; signature and types are provisional.
// Calls: [FUN_1010_0b0a, FUN_1010_0a38]
// Callers: [FUN_10a8_2096, FUN_1008_1328, FUN_10a0_1e02, FUN_10a8_37cc, FUN_10a8_1602]

/* WARNING: Removing unreachable block (ram,0x10a81d9a) */

void __stdcall16far FUN_10a8_1cb4(uint param_1)

{
  uint uVar1;
  int unaff_BP;
  long lVar2;
  undefined4 uVar3;
  undefined2 uVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  undefined2 uVar7;
  byte local_14;
  byte local_13;
  byte local_12;
  byte local_11;
  byte local_10;
  byte local_f;
  byte local_e;
  byte local_d;
  int local_c;
  int local_a;
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  FUN_1010_0a38(&local_10);
  uVar7 = 0;
  uVar6 = 100;
  uVar5 = 0;
  uVar4 = 0x3c;
  lVar2 = FUN_1010_0b0a(local_10,0,0x3c,0);
  lVar2 = FUN_1010_0b0a(lVar2 + (ulong)local_f,uVar4,uVar5);
  uVar3 = FUN_1010_0b0a(lVar2 + (ulong)local_e,uVar6,uVar7);
  uVar1 = (uint)uVar3 + (uint)local_d;
  local_c = uVar1 + param_1;
  local_a = (int)((ulong)uVar3 >> 0x10) + (uint)CARRY2((uint)uVar3,(uint)local_d) +
            (uint)CARRY2(uVar1,param_1);
  do {
    FUN_1010_0a38(&local_14);
    uVar7 = 0;
    uVar6 = 100;
    uVar5 = 0;
    uVar4 = 0x3c;
    lVar2 = FUN_1010_0b0a(local_14,0,0x3c,0);
    lVar2 = FUN_1010_0b0a(lVar2 + (ulong)local_13,uVar4,uVar5);
    lVar2 = FUN_1010_0b0a(lVar2 + (ulong)local_12,uVar6,uVar7);
    local_8 = lVar2 + (ulong)local_11;
    if (local_14 < local_10) {
      local_8 = local_8 + 0x83d600;
    }
  } while (local_8 < CONCAT22(local_a,local_c));
  return;
}


