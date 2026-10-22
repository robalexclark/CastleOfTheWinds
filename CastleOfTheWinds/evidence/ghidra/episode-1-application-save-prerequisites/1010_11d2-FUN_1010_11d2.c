// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:11d2; signature and types are provisional.
// Calls: [FUN_1010_1c52, FUN_1010_22c4]
// Callers: [FUN_1010_01fa]

uint __cdecl16far FUN_1010_11d2(undefined2 *param_1)

{
  byte *pbVar1;
  byte bVar2;
  int iVar3;
  uint uVar4;
  
  bVar2 = *(byte *)(param_1 + 3);
  if (((bVar2 & 0x83) != 0) && ((bVar2 & 0x40) == 0)) {
    if ((bVar2 & 2) == 0) {
      *(byte *)(param_1 + 3) = bVar2 | 1;
      if (((bVar2 & 0xc) == 0) && ((*(byte *)(param_1 + 0x50) & 1) == 0)) {
        FUN_1010_22c4(param_1);
      }
      *param_1 = param_1[2];
      uVar4 = (uint)*(byte *)((int)param_1 + 7);
      iVar3 = FUN_1010_1c52();
      if (iVar3 == 0) {
        *(byte *)(param_1 + 3) = *(byte *)(param_1 + 3) | 0x10;
      }
      else {
        if (iVar3 != -1) {
          if (((*(byte *)(uVar4 + 0x8ac) & 0x82) == 0x82) && ((*(byte *)(param_1 + 3) & 0x82) == 0))
          {
            pbVar1 = (byte *)(param_1 + 0x50);
            *pbVar1 = *pbVar1 | 0x20;
          }
          param_1[1] = iVar3 + -1;
          bVar2 = *(byte *)*param_1;
          *param_1 = (byte *)*param_1 + 1;
          return (uint)bVar2;
        }
        *(byte *)(param_1 + 3) = *(byte *)(param_1 + 3) | 0x20;
      }
      param_1[1] = 0;
    }
    else {
      *(byte *)(param_1 + 3) = *(byte *)(param_1 + 3) | 0x20;
    }
  }
  return 0xffff;
}


