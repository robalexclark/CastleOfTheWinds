// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1058:1822; signature and types are provisional.
// Calls: [FUN_1010_0a70, FUN_1068_044a, FUN_1058_1822]
// Callers: [FUN_1058_176a, FUN_1058_1822]

undefined4 __stdcall16far
FUN_1058_1822(int param_1,uint param_2,int param_3,uint param_4,int param_5,int *param_6)

{
  uint *puVar1;
  int *piVar2;
  uint uVar3;
  int *piVar4;
  int iVar5;
  int iVar6;
  int iVar7;
  int unaff_BP;
  undefined4 uVar8;
  undefined1 local_a [2];
  undefined4 local_8;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar7 = param_1 * 5 + *param_6;
  piVar4 = (int *)*(undefined2 *)(iVar7 + 0x2b);
  local_8 = FUN_1010_0a70((param_4 - param_2) + 9,
                          ((param_5 - param_3) - (uint)(param_4 < param_2)) +
                          (uint)(0xfff6 < param_4 - param_2),10,0);
  iVar5 = (int)((ulong)local_8 >> 0x10);
  iVar7 = *(int *)*(undefined2 *)(iVar7 + 0x2b);
  iVar6 = *(int *)(iVar7 + 0x14);
  uVar8 = local_8;
  if ((iVar6 <= iVar5) && ((iVar6 < iVar5 || (*(uint *)(iVar7 + 0x12) < (uint)local_8)))) {
    uVar8 = FUN_1058_1822(param_1 + 1,*(undefined2 *)(*piVar4 + 0x12),
                          *(undefined2 *)(*piVar4 + 0x14),local_8,param_6);
    iVar7 = *piVar4;
    puVar1 = (uint *)(iVar7 + 0x12);
    uVar3 = *puVar1;
    *puVar1 = *puVar1 + (uint)uVar8;
    piVar2 = (int *)(iVar7 + 0x14);
    *piVar2 = *piVar2 + (int)((ulong)uVar8 >> 0x10) + (uint)CARRY2(uVar3,(uint)uVar8);
    uVar8 = local_8;
  }
  local_8._2_2_ = (int)((ulong)uVar8 >> 0x10);
  local_8._0_2_ = (uint)uVar8;
  iVar7 = *piVar4;
  puVar1 = (uint *)(iVar7 + 0x12);
  uVar3 = *puVar1;
  *puVar1 = *puVar1 - (uint)local_8;
  piVar2 = (int *)(iVar7 + 0x14);
  *piVar2 = (*piVar2 - local_8._2_2_) - (uint)(uVar3 < (uint)local_8);
  iVar7 = (uint)local_8 * 9;
  iVar6 = (((local_8._2_2_ << 1 | (uint)((int)(uint)local_8 < 0)) << 1 |
           (uint)((int)((uint)local_8 << 1) < 0)) << 1 | (uint)((int)((uint)local_8 << 2) < 0)) +
          local_8._2_2_ + (uint)CARRY2((uint)local_8 * 8,(uint)local_8);
  local_8 = uVar8;
  FUN_1068_044a(local_a,1,iVar7,iVar6,iVar7,iVar6,param_6);
  return CONCAT22((((local_8._2_2_ << 1 | (uint)((int)(uint)local_8 < 0)) << 1 |
                   (uint)((int)((uint)local_8 << 1) < 0)) + local_8._2_2_ +
                  (uint)CARRY2((uint)local_8 * 4,(uint)local_8)) * 2 |
                  (uint)((int)((uint)local_8 * 5) < 0),(uint)local_8 * 10);
}


