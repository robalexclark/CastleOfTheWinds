// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1040:1768; signature and types are provisional.
// Calls: [FUN_1040_1820, FUN_1050_044a, FUN_1040_16b4, FUN_10c8_1c94]
// Callers: [CHURCHDLGPROC, FUN_10c8_0ed2]

void __stdcall16far FUN_1040_1768(uint param_1,uint param_2)

{
  uint *puVar1;
  int *piVar2;
  int *piVar3;
  int *piVar4;
  int iVar5;
  uint uVar6;
  uint in_DX;
  int unaff_BP;
  bool bVar7;
  undefined4 uVar8;
  undefined1 local_a [2];
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  piVar3 = (int *)*(undefined2 *)(*DAT_10d8_4ef0 + 0x71);
  uVar6 = FUN_1040_16b4();
  if ((in_DX <= param_2) && ((in_DX < param_2 || (uVar6 < param_1)))) {
    bVar7 = CARRY2(DAT_10d8_4d68,uVar6 - param_1);
    DAT_10d8_4d68 = DAT_10d8_4d68 + (uVar6 - param_1);
    DAT_10d8_4d6a = DAT_10d8_4d6a + ((in_DX - param_2) - (uint)(uVar6 < param_1)) + (uint)bVar7;
    param_1 = uVar6;
    param_2 = in_DX;
    if (in_DX == 0 && uVar6 == 0) {
      return;
    }
  }
  piVar4 = (int *)*(undefined2 *)(*piVar3 + 0x2b);
  iVar5 = *(int *)*(undefined2 *)(*piVar3 + 0x2b);
  local_8 = *(uint *)(iVar5 + 0x12);
  local_6 = *(uint *)(iVar5 + 0x14);
  if ((local_6 <= param_2) && ((local_6 < param_2 || (local_8 < param_1)))) {
    uVar8 = FUN_1040_1820(1,local_8,local_6,param_1,param_2,piVar3);
    iVar5 = *piVar4;
    puVar1 = (uint *)(iVar5 + 0x12);
    uVar6 = *puVar1;
    *puVar1 = *puVar1 + (uint)uVar8;
    piVar2 = (int *)(iVar5 + 0x14);
    *piVar2 = *piVar2 + (int)((ulong)uVar8 >> 0x10) + (uint)CARRY2(uVar6,(uint)uVar8);
  }
  iVar5 = *piVar4;
  puVar1 = (uint *)(iVar5 + 0x12);
  uVar6 = *puVar1;
  *puVar1 = *puVar1 - param_1;
  piVar2 = (int *)(iVar5 + 0x14);
  *piVar2 = (*piVar2 - param_2) - (uint)(uVar6 < param_1);
  FUN_1050_044a(local_a,0,param_1,param_2,param_1,param_2,piVar3);
  FUN_10c8_1c94();
  return;
}


