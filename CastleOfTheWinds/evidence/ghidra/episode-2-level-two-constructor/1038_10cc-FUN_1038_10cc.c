// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:10cc; signature and types are provisional.
// Calls: [FUN_1038_18fe, FUN_1038_1350]
// Callers: [FUN_1038_0c6c, FUN_1038_21c4]

void __stdcall16far
FUN_1038_10cc(int param_1,undefined2 param_2,undefined2 param_3,undefined2 param_4,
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
  uStack_4 = 0x10d8;
  FUN_1038_18fe(param_1,&local_10,&local_e,&local_c,&local_a,&local_8,&local_6,param_2,param_3,
                param_4,param_5);
  FUN_1038_1350(param_1 != 0,local_10,local_e,local_c,local_a,local_8,local_6);
  return;
}


