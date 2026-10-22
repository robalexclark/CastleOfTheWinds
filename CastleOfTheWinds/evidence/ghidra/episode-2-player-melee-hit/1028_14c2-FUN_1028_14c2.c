// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1028:14c2; signature and types are provisional.
// Calls: [FUN_1030_00ca, KERNEL::LOCALUNLOCK, FUN_1078_3e3a, FUN_1048_4fd4, FUN_1040_131e, FUN_1028_1608, KERNEL::LOCALLOCK, FUN_1078_561c, FUN_1078_5578, FUN_1078_3f04, FUN_1078_51d4]
// Callers: [FUN_1078_15b0, FUN_1028_1430, FUN_1090_0808]

undefined2 __stdcall16far
FUN_1028_14c2(int param_1,int param_2,undefined2 param_3,int param_4,undefined2 *param_5)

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
  uStack_4 = 0x10d8;
  local_8 = 0;
  local_6 = 0;
  iVar1 = LOCALLOCK();
  iVar2 = FUN_1078_3e3a(param_3,iVar1);
  if (iVar2 == 0) {
    iVar4 = FUN_1078_3f04(&param_4,param_3,iVar1);
    iVar2 = local_8;
    if (iVar4 != 0) {
      iVar2 = 1;
    }
    *(int *)(iVar1 + 2) = *(int *)(iVar1 + 2) - param_4;
    if (*(int *)(iVar1 + 2) < 1) {
      if (param_1 != 0) {
        FUN_1078_561c(1,param_4,iVar1);
      }
      uVar3 = 0x1078;
      if (param_2 != 0) {
        iVar1 = FUN_1078_51d4(iVar1);
        uVar3 = 0x1040;
        FUN_1040_131e(iVar1,iVar1 >> 0xf);
      }
      LOCALUNLOCK(uVar3,*(undefined2 *)*param_5);
      FUN_1028_1608(param_5);
      local_6 = 1;
    }
    else {
      if (param_1 != 0) {
        FUN_1078_561c(0,param_4,iVar1);
      }
      uVar3 = 0x1078;
      if (iVar2 != 0) {
        puVar6 = local_108;
        uVar5 = 0x1c;
        uVar3 = FUN_1078_5578(0,*(undefined1 *)(iVar1 + 1));
        uVar5 = FUN_1048_4fd4(0,0,0,0,uVar3,uVar5,puVar6);
        uVar3 = 0x1030;
        FUN_1030_00ca(0,uVar5);
      }
      LOCALUNLOCK(uVar3,*(undefined2 *)*param_5);
    }
  }
  else {
    if (param_1 != 0) {
      FUN_1078_561c(0,0,iVar1);
    }
    puVar6 = local_108;
    uVar5 = 0x47;
    uVar3 = FUN_1078_5578(0,*(undefined1 *)(iVar1 + 1));
    uVar3 = FUN_1048_4fd4(0,0,0,0,uVar3,uVar5,puVar6);
    FUN_1030_00ca(0,uVar3);
    LOCALUNLOCK(0x1030,*(undefined2 *)*param_5);
    local_6 = 0;
  }
  return local_6;
}


