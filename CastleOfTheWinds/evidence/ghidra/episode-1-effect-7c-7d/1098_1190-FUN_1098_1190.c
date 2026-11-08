// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1098:1190; signature and types are provisional.
// Calls: [USER::MESSAGEBOX, FUN_1058_0724, FUN_1098_12a6, FUN_1058_062a, FUN_1060_0000]
// Callers: [FUN_1098_1158]

undefined2 __stdcall16far
FUN_1098_1190(undefined2 *param_1,undefined2 *param_2,undefined2 param_3,undefined2 param_4)

{
  int iVar1;
  undefined2 uVar2;
  int unaff_BP;
  undefined2 unaff_SS;
  undefined1 local_108 [256];
  undefined2 local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar1 = FUN_1058_062a(5,&local_8,&local_6,*param_1,*param_2);
  if ((iVar1 == 0) && (iVar1 = FUN_1058_0724(5,&local_8,&local_6), iVar1 == 0)) {
    FUN_1060_0000(local_108,0x1ea);
    MESSAGEBOX(0x1060,0x30,0xb8,0x10f8,local_108,unaff_SS);
    return 0;
  }
  *param_2 = local_6;
  *param_1 = local_8;
  uVar2 = FUN_1098_12a6(1,param_3,param_4,local_8,local_6);
  return uVar2;
}


