// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:184a; signature and types are provisional.
// Calls: [FUN_1050_044a, FUN_1050_17b0]
// Callers: [FUN_10c8_0ed2, FUN_1050_0162]

undefined2 __stdcall16far FUN_1050_184a(undefined2 param_1,int *param_2)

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
  uStack_4 = 0x10d8;
  iVar2 = 0;
  do {
    local_6 = (int *)*(undefined2 *)(*param_2 + iVar2 + 0x2b);
    local_c = *(undefined2 *)(*local_6 + 0x12);
    local_a = *(undefined2 *)(*local_6 + 0x14);
    FUN_1050_044a(local_e,0,local_c,local_a,local_c,local_a,param_2);
    iVar1 = FUN_1050_17b0(param_1,local_6);
    if (iVar1 == 0) {
      FUN_1050_044a(local_e,1,local_c,local_a,local_c,local_a,param_2);
      return 0;
    }
    iVar1 = *local_6;
    *(undefined2 *)(iVar1 + 0x14) = 0;
    *(undefined2 *)(iVar1 + 0x12) = 0;
    iVar2 = iVar2 + 5;
  } while (iVar2 < 0x14);
  return 1;
}


