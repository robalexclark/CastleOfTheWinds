// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1048:1120; signature and types are provisional.
// Calls: [FUN_1060_4d72, FUN_1090_30a4, FUN_1048_00ca]
// Callers: [FUN_1090_2044]

void __stdcall16far FUN_1048_1120(int param_1,int param_2)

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
  uStack_4 = 0x10f8;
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
    if (bVar1 != 0x22) goto LAB_1048_1165;
    iVar3 = 0x3c4;
  }
  uVar4 = 0x3c6;
  uVar5 = 0xd4;
LAB_1048_1165:
  if (iVar3 == 0) {
    puVar6 = local_106;
    uVar5 = 0x1b;
    uVar2 = FUN_1090_30a4(0,*(undefined1 *)(param_2 + 1));
    iVar3 = 0;
    uVar4 = 0;
  }
  else {
    puVar6 = local_106;
    local_6 = uVar5;
    uVar2 = FUN_1090_30a4(0,*(undefined1 *)(param_2 + 1));
  }
  uVar4 = FUN_1060_4d72(0,0,uVar4,iVar3,uVar2,uVar5,puVar6);
  FUN_1048_00ca(1,uVar4);
  return;
}


