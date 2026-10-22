// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1030:1060; signature and types are provisional.
// Calls: [FUN_1048_4fd4, FUN_1078_5578, FUN_1030_00ca]
// Callers: [FUN_1078_4204]

void __stdcall16far FUN_1030_1060(int param_1,int param_2)

{
  byte bVar1;
  undefined2 uVar2;
  int unaff_BP;
  int iVar3;
  undefined2 uVar4;
  undefined2 uVar5;
  undefined1 *puVar6;
  undefined1 local_106 [256];
  undefined2 local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar4 = 0;
  iVar3 = 0;
  bVar1 = *(byte *)(param_1 + 1) >> 1;
  if (bVar1 == 0x1d) {
    iVar3 = 0x284;
  }
  else if (bVar1 == 0x1e) {
    iVar3 = 0x285;
  }
  else {
    uVar5 = local_6;
    if (bVar1 != 0x22) goto LAB_1030_10a5;
    iVar3 = 0x3c4;
  }
  uVar4 = 0x3c6;
  uVar5 = 0xd4;
LAB_1030_10a5:
  if (iVar3 == 0) {
    puVar6 = local_106;
    uVar5 = 0x1b;
    uVar2 = FUN_1078_5578(0,*(undefined1 *)(param_2 + 1));
    iVar3 = 0;
    uVar4 = 0;
  }
  else {
    puVar6 = local_106;
    local_6 = uVar5;
    uVar2 = FUN_1078_5578(0,*(undefined1 *)(param_2 + 1));
  }
  uVar4 = FUN_1048_4fd4(0,0,uVar4,iVar3,uVar2,uVar5,puVar6);
  FUN_1030_00ca(1,uVar4);
  return;
}


