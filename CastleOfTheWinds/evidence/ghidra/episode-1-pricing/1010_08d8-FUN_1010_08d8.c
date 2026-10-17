// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1010:08d8; signature and types are provisional.
// Calls: []
// Callers: [FUN_1078_0808, FUN_1030_0e16]

int __cdecl16far FUN_1010_08d8(byte *param_1,byte *param_2)

{
  byte bVar1;
  byte *pbVar2;
  int iVar3;
  byte *pbVar4;
  undefined2 unaff_SS;
  byte local_22 [32];
  
  pbVar4 = local_22;
  for (iVar3 = 0x10; iVar3 != 0; iVar3 = iVar3 + -1) {
    pbVar2 = pbVar4;
    pbVar4 = pbVar4 + 2;
    pbVar2[0] = 0;
    pbVar2[1] = 0;
  }
  while( true ) {
    pbVar2 = param_2;
    param_2 = param_2 + 1;
    bVar1 = *pbVar2;
    if (bVar1 == 0) break;
    local_22[bVar1 >> 3] = local_22[bVar1 >> 3] | '\x01' << (bVar1 & 7);
  }
  iVar3 = -1;
  do {
    iVar3 = iVar3 + 1;
    pbVar2 = param_1;
    param_1 = param_1 + 1;
    bVar1 = *pbVar2;
    if (bVar1 == 0) {
      return iVar3;
    }
  } while (('\x01' << (bVar1 & 7) & local_22[bVar1 >> 3]) == 0);
  return iVar3;
}


