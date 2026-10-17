// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:0e30; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_0a3a]

void __stdcall16far
FUN_1050_0e30(undefined2 param_1,int param_2,int param_3,uint param_4,uint param_5)

{
  undefined2 *puVar1;
  int iVar2;
  undefined2 local_e;
  undefined2 local_a;
  
  if (param_5 < param_5 + param_3) {
    local_a = param_5 << 6;
    local_e = (param_5 + param_3) - param_5;
    do {
      if (param_4 < param_2 + param_4) {
        puVar1 = (undefined2 *)((local_a + param_4) * 3 + 0xce2);
        iVar2 = (param_2 + param_4) - param_4;
        do {
          *puVar1 = CONCAT11((char)((uint)*puVar1 >> 8),1);
          *(byte *)((int)puVar1 + 1) = *(byte *)((int)puVar1 + 1) | 0x20;
          puVar1 = (undefined2 *)((int)puVar1 + 3);
          iVar2 = iVar2 + -1;
        } while (iVar2 != 0);
      }
      local_a = local_a + 0x40;
      local_e = local_e + -1;
    } while (local_e != 0);
  }
  return;
}


