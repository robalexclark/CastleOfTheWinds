// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:359c; signature and types are provisional.
// Calls: [FUN_1090_3108, FUN_1060_4d72, KERNEL::LOCALUNLOCK, FUN_10a8_13fe, FUN_1090_30a4, USER::SETCURSOR, FUN_1090_2c0c, FUN_10a8_2006, KERNEL::LOCALLOCK, FUN_10a0_1418, FUN_1048_00ca, FUN_1090_18fe]
// Callers: [FUN_10a8_0332]

void __stdcall16far FUN_10a8_359c(int param_1,int param_2)

{
  int iVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  undefined2 uVar5;
  int unaff_BP;
  undefined2 uVar6;
  undefined1 *puVar7;
  undefined1 local_5c [80];
  undefined2 local_c;
  undefined2 local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  DAT_10f8_4eac = DAT_10f8_3d72;
  uVar5 = DAT_10f8_3d72;
  SETCURSOR();
  FUN_10a8_13fe(1,&param_1,&param_2);
  uVar2 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xce4);
  if ((uVar2 != 0) &&
     (iVar1 = *(int *)*(undefined2 *)((undefined2 *)&DAT_10f8_4960)[uVar2], iVar1 != 0)) {
    iVar3 = LOCALLOCK(0x2cf0,iVar1,uVar5);
    FUN_1090_3108(iVar3);
    iVar4 = FUN_1090_2c0c(0,1,iVar3);
    if (iVar4 == 0) {
      local_6 = (uint)*(byte *)(iVar3 + 0x16);
      local_8 = (uint)*(byte *)(iVar3 + 0x17);
      FUN_10a8_2006(&local_c,&local_a,local_8,local_6);
      FUN_1090_18fe(local_c,local_a,iVar3);
      uVar5 = 0x10a0;
      FUN_10a0_1418(local_8,local_6,iVar3);
    }
    else {
      puVar7 = local_5c;
      uVar6 = 0x47;
      uVar5 = FUN_1090_30a4(0,*(undefined1 *)(iVar3 + 1));
      uVar6 = FUN_1060_4d72(0,0,0,0,uVar5,uVar6,puVar7);
      uVar5 = 0x1048;
      FUN_1048_00ca(0,uVar6);
    }
    LOCALUNLOCK(uVar5,iVar1);
  }
  return;
}


