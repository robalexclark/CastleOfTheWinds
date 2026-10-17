// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b0:2452; signature and types are provisional.
// Calls: [FUN_1010_0c82, KERNEL::LOCALLOCK, FUN_1058_1f58, KERNEL::LOCALUNLOCK]
// Callers: [FUN_10b0_22e6]

undefined2 __stdcall16far FUN_10b0_2452(undefined4 *param_1)

{
  byte *pbVar1;
  uint uVar2;
  undefined2 uVar3;
  int iVar4;
  undefined2 uVar5;
  byte *pbVar6;
  undefined2 uVar7;
  uint uVar8;
  
  pbVar1 = (byte *)*param_1;
  uVar5 = (undefined2)((ulong)pbVar1 >> 0x10);
  uVar2 = (uint)*pbVar1;
  pbVar6 = (byte *)pbVar1 + 1;
  uVar7 = uVar5;
  uVar8 = uVar2;
  uVar3 = FUN_1058_1f58(uVar2 + 1,0x42);
  iVar4 = LOCALLOCK(0x1058,uVar3,pbVar6,uVar7,uVar8);
  FUN_1010_0c82(iVar4,0x10f8);
  *(undefined1 *)(iVar4 + uVar2) = 0;
  *(byte **)param_1 = (byte *)pbVar1 + 1 + uVar2;
  *(undefined2 *)((int)param_1 + 2) = uVar5;
  LOCALUNLOCK(0x1010,uVar3);
  return uVar3;
}


