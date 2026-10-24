// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:2006; signature and types are provisional.
// Calls: [FUN_1040_072a, FUN_1040_1176]
// Callers: [FUN_1090_355a, FUN_1090_1f96, FUN_1078_499e]

void __stdcall16far
FUN_1090_2006(undefined2 *param_1,undefined2 *param_2,undefined2 param_3,undefined2 param_4)

{
  int iVar1;
  uint uVar2;
  int unaff_BP;
  int iVar3;
  undefined2 local_c;
  undefined2 local_a;
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  iVar3 = 0;
  do {
    iVar3 = iVar3 + 1;
    if (9 < iVar3) {
LAB_1090_2068:
      if (iVar3 == 10) {
        local_a = local_6;
        local_c = local_8;
      }
      *param_2 = local_a;
      *param_1 = local_c;
      return;
    }
    iVar1 = FUN_1040_072a(0xd,&local_c,&local_a);
    if (iVar1 == 0) {
      FUN_1040_072a(0,&local_c,&local_a);
      goto LAB_1090_2068;
    }
    uVar2 = FUN_1040_1176(local_c,local_a,param_3,param_4);
    if (10 < uVar2) goto LAB_1090_2068;
    local_6 = local_a;
    local_8 = local_c;
  } while( true );
}


