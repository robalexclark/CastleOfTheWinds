// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:355a; signature and types are provisional.
// Calls: [FUN_1088_144e, FUN_1078_3abe, KERNEL::LOCALUNLOCK, USER::SETCURSOR, FUN_1090_2006, FUN_1090_13fe, FUN_1078_50d6, FUN_1078_55dc, KERNEL::LOCALLOCK, FUN_1078_5578, FUN_1048_4fd4, FUN_1030_00ca]
// Callers: [FUN_1090_0332]

void __stdcall16far FUN_1090_355a(int param_1,int param_2)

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
  uStack_4 = 0x10d8;
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  uVar5 = DAT_10d8_3d82;
  SETCURSOR();
  FUN_1090_13fe(1,&param_1,&param_2);
  uVar2 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xcf4);
  if ((uVar2 != 0) &&
     (iVar1 = *(int *)*(undefined2 *)((undefined2 *)&DAT_10d8_4a66)[uVar2], iVar1 != 0)) {
    iVar3 = LOCALLOCK(0x32f0,iVar1,uVar5);
    FUN_1078_55dc(iVar3);
    iVar4 = FUN_1078_50d6(0,1,iVar3);
    if (iVar4 == 0) {
      local_6 = (uint)*(byte *)(iVar3 + 0x16);
      local_8 = (uint)*(byte *)(iVar3 + 0x17);
      FUN_1090_2006(&local_c,&local_a,local_8,local_6);
      FUN_1078_3abe(local_c,local_a,iVar3);
      uVar5 = 0x1088;
      FUN_1088_144e(local_8,local_6,iVar3);
    }
    else {
      puVar7 = local_5c;
      uVar6 = 0x47;
      uVar5 = FUN_1078_5578(0,*(undefined1 *)(iVar3 + 1));
      uVar6 = FUN_1048_4fd4(0,0,0,0,uVar5,uVar6,puVar7);
      uVar5 = 0x1030;
      FUN_1030_00ca(0,uVar6);
    }
    LOCALUNLOCK(uVar5,iVar1);
  }
  return;
}


