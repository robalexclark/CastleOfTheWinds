// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:18c4; signature and types are provisional.
// Calls: [FUN_1070_20d8, FUN_1068_044a, FUN_1068_0000]
// Callers: [FUN_1090_2d98]

int __stdcall16far FUN_1068_18c4(uint param_1,uint param_2,int param_3,int *param_4)

{
  uint *puVar1;
  int *piVar2;
  uint uVar3;
  int iVar4;
  int iVar5;
  int unaff_BP;
  undefined1 local_a [2];
  int *local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;

  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_8 = (int *)*(int *)(param_3 * 5 + *param_4 + 0x26);
  if (local_8 != (int *)0x0) {
    uVar3 = *(uint *)(*local_8 + 0x14);
    if ((param_2 <= uVar3) &&
       (((uVar3 != param_2 || (param_1 <= *(uint *)(*local_8 + 0x12))) &&
        (iVar5 = FUN_1068_0000(1), iVar5 != 0)))) {
      local_6 = iVar5;
      FUN_1070_20d8(param_1,param_2,param_3,iVar5);
      iVar4 = *local_8;
      puVar1 = (uint *)(iVar4 + 0x12);
      uVar3 = *puVar1;
      *puVar1 = *puVar1 - param_1;
      piVar2 = (int *)(iVar4 + 0x14);
      *piVar2 = (*piVar2 - param_2) - (uint)(uVar3 < param_1);
      FUN_1068_044a(local_a,0,param_1,param_2,param_1,param_2,param_4);
      return iVar5;
    }
  }
  return 0;
}
