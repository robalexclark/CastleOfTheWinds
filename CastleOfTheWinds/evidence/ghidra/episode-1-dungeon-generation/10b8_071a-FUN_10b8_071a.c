// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10b8:071a; signature and types are provisional.
// Calls: [FUN_1058_1f58, FUN_1010_0c82]
// Callers: [FUN_1050_1f42]

int * __stdcall16far FUN_10b8_071a(int param_1)

{
  byte bVar1;
  byte bVar2;
  undefined2 uVar3;
  byte *pbVar4;
  int iVar5;
  int *piVar6;
  
  uVar3 = *(undefined2 *)(param_1 * 2 + 0x634);
  pbVar4 = (byte *)*(undefined2 *)(param_1 * 2 + 0x43);
  bVar1 = pbVar4[1];
  bVar2 = *pbVar4;
  piVar6 = (int *)FUN_1058_1f58((uint)bVar1 * (uint)bVar2 + 0xc,0x42);
  iVar5 = *piVar6;
  FUN_1010_0c82(iVar5,0x10f8,pbVar4,0x1058,0xc);
  FUN_1010_0c82(iVar5 + 0xc,0x10f8,uVar3,0x1010,(uint)bVar1 * (uint)bVar2);
  return piVar6;
}


