// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1080:1bf0; signature and types are provisional.
// Calls: [FUN_1080_1d06, FUN_1048_0000, FUN_1040_0630, FUN_1040_072a, USER::MESSAGEBOX]
// Callers: [FUN_1078_2a66, FUN_1078_278c, FUN_1078_2d50, FUN_1078_2518, FUN_1078_3074, FUN_1080_1bb8]

undefined2 __stdcall16far
FUN_1080_1bf0(undefined2 *param_1,undefined2 *param_2,undefined2 param_3,undefined2 param_4)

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
  uStack_4 = 0x10d8;
  iVar1 = FUN_1040_0630(5,&local_8,&local_6,*param_1,*param_2);
  if ((iVar1 == 0) && (iVar1 = FUN_1040_072a(5,&local_8,&local_6), iVar1 == 0)) {
    FUN_1048_0000(local_108,0x1ea);
    MESSAGEBOX(0x1048,0x30,0xb8,0x10d8,local_108,unaff_SS);
    return 0;
  }
  *param_2 = local_6;
  *param_1 = local_8;
  uVar2 = FUN_1080_1d06(1,param_3,param_4,local_8,local_6);
  return uVar2;
}


