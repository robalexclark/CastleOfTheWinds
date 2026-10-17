// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:0eb2; signature and types are provisional.
// Calls: [FUN_1050_16ea, FUN_1050_1136]
// Callers: [FUN_1050_1f42, FUN_1050_0a3a]

void __stdcall16far
FUN_1050_0eb2(int param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
             undefined2 param_5)

{
  int unaff_BP;
  undefined2 local_10;
  undefined2 local_e;
  undefined2 local_c;
  undefined2 local_a;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  FUN_1050_16ea(param_1,&local_10,&local_e,&local_c,&local_a,&local_8,&local_6,param_2,param_3,
                param_4,param_5);
  FUN_1050_1136(param_1 != 0,local_10,local_e,local_c,local_a,local_8,local_6);
  return;
}


