// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:044a; signature and types are provisional.
// Calls: []
// Callers: [NUMBERDLGPROC, FUN_1050_184a, FUN_1050_06d2, FUN_1050_0162, FUN_1040_1820, FUN_1050_17b0, FUN_1070_0564, FUN_1040_18f4, FUN_1040_1768, FUN_1050_18da]

void __stdcall16far
FUN_1050_044a(uint *param_1,int param_2,uint param_3,int param_4,uint param_5,int param_6,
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
    *param_1 = (uint)(DAT_10d8_4ef0 == param_7);
    param_7 = (int *)*(undefined2 *)(iVar3 + 10);
  } while (param_7 != (int *)0x0);
  return;
}


