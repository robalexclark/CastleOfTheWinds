// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 10a0:07aa; signature and types are provisional.
// Calls: [FUN_1040_1f56, FUN_1010_0c82]
// Callers: [FUN_1038_21c4]

int * __stdcall16far FUN_10a0_07aa(int param_1)

{
  byte bVar1;
  byte bVar2;
  undefined2 uVar3;
  byte *pbVar4;
  int iVar5;
  int *piVar6;
  
  uVar3 = *(undefined2 *)(param_1 * 2 + 0x6c5);
  pbVar4 = (byte *)*(undefined2 *)(param_1 * 2 + 0x43);
  bVar1 = pbVar4[1];
  bVar2 = *pbVar4;
  piVar6 = (int *)FUN_1040_1f56((uint)bVar1 * (uint)bVar2 + 0xc,0x42);
  iVar5 = *piVar6;
  FUN_1010_0c82(iVar5,0x10d8,pbVar4,0x1040,0xc);
  FUN_1010_0c82(iVar5 + 0xc,0x10d8,uVar3,0x1010,(uint)bVar1 * (uint)bVar2);
  return piVar6;
}


