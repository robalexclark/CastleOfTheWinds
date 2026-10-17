// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:17f8; signature and types are provisional.
// Calls: [FUN_1068_0162, FUN_1068_0066, FUN_1028_07d0]
// Callers: [FUN_1040_125a]

void __stdcall16far FUN_1040_17f8(int param_1,int param_2,undefined2 param_3)

{
  int iVar1;
  uint uVar2;
  
  uVar2 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xce4);
  if ((uVar2 == 0) ||
     (iVar1 = *(int *)(*(int *)((undefined2 *)&DAT_10f8_4960)[uVar2] + 2), iVar1 == 0)) {
    iVar1 = FUN_1028_07d0(param_1,param_2);
  }
  if ((iVar1 != 0) && (iVar1 = FUN_1068_0162(0,0xffff,iVar1,param_3), iVar1 != 0)) {
    return;
  }
  FUN_1068_0066(param_3);
  return;
}


