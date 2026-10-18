// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:1a88; signature and types are provisional.
// Calls: []
// Callers: [FUN_1050_0a3a]

void __stdcall16far FUN_1050_1a88(uint param_1,uint param_2,uint param_3,uint param_4)

{
  int iVar1;
  int iVar2;
  undefined2 local_e;
  undefined2 local_a;
  
  if (param_4 < param_2) {
    local_a = (param_4 * 0x40 + param_3) * 3 + 0xce2;
    local_e = param_2 - param_4;
    do {
      if (param_3 < param_1) {
        iVar1 = param_1 - param_3;
        iVar2 = local_a;
        do {
          *(byte *)(iVar2 + 1) = *(byte *)(iVar2 + 1) | 0xc;
          iVar2 = iVar2 + 3;
          iVar1 = iVar1 + -1;
        } while (iVar1 != 0);
      }
      local_a = local_a + 0xc0;
      local_e = local_e + -1;
    } while (local_e != 0);
  }
  return;
}


