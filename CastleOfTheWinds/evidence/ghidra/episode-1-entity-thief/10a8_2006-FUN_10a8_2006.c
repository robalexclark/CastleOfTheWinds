// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:2006; signature and types are provisional.
// Calls: [FUN_1058_0724, FUN_1058_1178]
// Callers: [FUN_10a8_359c, FUN_10a8_1f96, FUN_1090_27de]

void __stdcall16far
FUN_10a8_2006(undefined2 *param_1,undefined2 *param_2,undefined2 param_3,undefined2 param_4)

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
  uStack_4 = 0x10f8;
  iVar3 = 0;
  do {
    iVar3 = iVar3 + 1;
    if (9 < iVar3) {
LAB_10a8_2068:
      if (iVar3 == 10) {
        local_a = local_6;
        local_c = local_8;
      }
      *param_2 = local_a;
      *param_1 = local_c;
      return;
    }
    iVar1 = FUN_1058_0724(0xd,&local_c,&local_a);
    if (iVar1 == 0) {
      FUN_1058_0724(0,&local_c,&local_a);
      goto LAB_10a8_2068;
    }
    uVar2 = FUN_1058_1178(local_c,local_a,param_3,param_4);
    if (10 < uVar2) goto LAB_10a8_2068;
    local_6 = local_a;
    local_8 = local_c;
  } while( true );
}
