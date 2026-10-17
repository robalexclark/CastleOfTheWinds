// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:044a; signature and types are provisional.
// Calls: []
// Callers: [FUN_1068_06d4, FUN_1068_18c4, FUN_1058_176a, FUN_1068_1834, FUN_1088_0534, NUMBERDLGPROC, FUN_1058_1822, FUN_1068_179a, FUN_1058_18f6, FUN_1068_0162]

void __stdcall16far
FUN_1068_044a(uint *param_1,int param_2,uint param_3,int param_4,uint param_5,int param_6,
             int *param_7)

{
  uint *puVar1;
  uint uVar2;
  int iVar3;
  bool bVar4;
  
  if (param_2 == 0) {
    bVar4 = param_5 != 0;
    param_5 = -param_5;
    param_6 = -(param_6 + (uint)bVar4);
    bVar4 = param_3 != 0;
    param_3 = -param_3;
    param_4 = -(param_4 + (uint)bVar4);
  }
  do {
    iVar3 = *param_7;
    puVar1 = (uint *)(iVar3 + 0xc);
    uVar2 = *puVar1;
    *puVar1 = *puVar1 + param_5;
    *(int *)(iVar3 + 0xe) = *(int *)(iVar3 + 0xe) + param_6 + (uint)CARRY2(uVar2,param_5);
    puVar1 = (uint *)(iVar3 + 0x10);
    uVar2 = *puVar1;
    *puVar1 = *puVar1 + param_3;
    *(int *)(iVar3 + 0x12) = *(int *)(iVar3 + 0x12) + param_4 + (uint)CARRY2(uVar2,param_3);
    if ((*(byte *)(iVar3 + 9) & 0x20) != 0) {
      param_4 = 0;
      param_3 = 0;
    }
    if ((*(byte *)(iVar3 + 9) & 0x10) != 0) {
      param_6 = 0;
      param_5 = 0;
    }
    *param_1 = (uint)(DAT_10f8_4dea == param_7);
    param_7 = (int *)*(undefined2 *)(iVar3 + 10);
  } while (param_7 != (int *)0x0);
  return;
}


