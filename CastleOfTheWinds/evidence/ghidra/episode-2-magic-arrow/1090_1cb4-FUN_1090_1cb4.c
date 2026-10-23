// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:1cb4; signature and types are provisional.
// Calls: [FUN_1010_0a38, FUN_1010_0b0a]
// Callers: [FUN_1088_1e82, FUN_1008_1328, FUN_1078_4c26, FUN_1090_3780, FUN_1090_2096, FUN_1078_59fa, FUN_1090_2662, FUN_1090_1602]

/* WARNING: Removing unreachable block (ram,0x10901d9a) */

void __stdcall16far FUN_1090_1cb4(uint param_1)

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
  uStack_4 = 0x10d8;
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


