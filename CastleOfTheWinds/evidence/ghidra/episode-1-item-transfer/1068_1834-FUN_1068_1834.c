// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:1834; signature and types are provisional.
// Calls: [FUN_1068_179a, FUN_1068_044a]
// Callers: [FUN_1020_0ed0, FUN_1068_0162]

undefined2 __stdcall16far FUN_1068_1834(undefined2 param_1,int *param_2)

{
  int iVar1;
  int unaff_BP;
  int iVar2;
  undefined1 local_e [2];
  undefined2 local_c;
  undefined2 local_a;
  int *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar2 = 0;
  do {
    local_6 = (int *)*(undefined2 *)(*param_2 + iVar2 + 0x2b);
    local_c = *(undefined2 *)(*local_6 + 0x12);
    local_a = *(undefined2 *)(*local_6 + 0x14);
    FUN_1068_044a(local_e,0,local_c,local_a,local_c,local_a,param_2);
    iVar1 = FUN_1068_179a(param_1,local_6);
    if (iVar1 == 0) {
      FUN_1068_044a(local_e,1,local_c,local_a,local_c,local_a,param_2);
      return 0;
    }
    iVar1 = *local_6;
    *(undefined2 *)(iVar1 + 0x14) = 0;
    *(undefined2 *)(iVar1 + 0x12) = 0;
    iVar2 = iVar2 + 5;
  } while (iVar2 < 0x14);
  return 1;
}


