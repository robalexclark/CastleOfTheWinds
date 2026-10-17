// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1040:149e; signature and types are provisional.
// Calls: [FUN_1090_2d0a, FUN_1058_1320, FUN_1090_1c7a, KERNEL::LOCALLOCK, FUN_1090_1d44, FUN_1090_3148, FUN_1040_15e4, FUN_1090_30a4, FUN_1060_4d72, FUN_1048_00ca, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1040_140c, FUN_10a8_0808]

undefined2 __stdcall16far
FUN_1040_149e(int param_1,int param_2,undefined2 param_3,int param_4,undefined2 *param_5)

{
  int iVar1;
  int iVar2;
  undefined2 uVar3;
  int iVar4;
  int unaff_BP;
  undefined2 uVar5;
  undefined1 *puVar6;
  undefined1 local_108 [256];
  int local_8;
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  local_8 = 0;
  local_6 = 0;
  iVar1 = LOCALLOCK();
  iVar2 = FUN_1090_1c7a(param_3,iVar1);
  if (iVar2 == 0) {
    iVar4 = FUN_1090_1d44(&param_4,param_3,iVar1);
    iVar2 = local_8;
    if (iVar4 != 0) {
      iVar2 = 1;
    }
    *(int *)(iVar1 + 2) = *(int *)(iVar1 + 2) - param_4;
    if (*(int *)(iVar1 + 2) < 1) {
      if (param_1 != 0) {
        FUN_1090_3148(1,param_4,iVar1);
      }
      uVar3 = 0x1090;
      if (param_2 != 0) {
        iVar1 = FUN_1090_2d0a(iVar1);
        uVar3 = 0x1058;
        FUN_1058_1320(iVar1,iVar1 >> 0xf);
      }
      LOCALUNLOCK(uVar3,*(undefined2 *)*param_5);
      FUN_1040_15e4(param_5);
      local_6 = 1;
    }
    else {
      if (param_1 != 0) {
        FUN_1090_3148(0,param_4,iVar1);
      }
      uVar3 = 0x1090;
      if (iVar2 != 0) {
        puVar6 = local_108;
        uVar5 = 0x1c;
        uVar3 = FUN_1090_30a4(0,*(undefined1 *)(iVar1 + 1));
        uVar5 = FUN_1060_4d72(0,0,0,0,uVar3,uVar5,puVar6);
        uVar3 = 0x1048;
        FUN_1048_00ca(0,uVar5);
      }
      LOCALUNLOCK(uVar3,*(undefined2 *)*param_5);
    }
  }
  else {
    if (param_1 != 0) {
      FUN_1090_3148(0,0,iVar1);
    }
    puVar6 = local_108;
    uVar5 = 0x47;
    uVar3 = FUN_1090_30a4(0,*(undefined1 *)(iVar1 + 1));
    uVar3 = FUN_1060_4d72(0,0,0,0,uVar3,uVar5,puVar6);
    FUN_1048_00ca(0,uVar3);
    LOCALUNLOCK(0x1048,*(undefined2 *)*param_5);
    local_6 = 0;
  }
  return local_6;
}


