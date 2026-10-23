// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:311a; signature and types are provisional.
// Calls: [FUN_1048_4fd4, FUN_1068_0000, USER::SETCURSOR, FUN_1090_13fe, FUN_1078_5578, FUN_1078_50d6, FUN_1088_1504, FUN_1078_55dc, FUN_1030_00ca]
// Callers: [FUN_1090_0332]

void __stdcall16far FUN_1090_311a(int param_1,int param_2)

{
  undefined2 *puVar1;
  int *piVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  undefined2 uVar6;
  undefined1 *puVar7;
  int unaff_BP;
  undefined2 uVar8;
  undefined1 local_d4 [128];
  undefined1 local_54 [80];
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  SETCURSOR();
  FUN_1090_13fe(1,&param_1,&param_2);
  uVar4 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xcf4);
  if (uVar4 != 0) {
    puVar1 = (undefined2 *)((undefined2 *)&DAT_10d8_4a66)[uVar4];
    piVar2 = (int *)*puVar1;
    if (*piVar2 != 0) {
      iVar3 = *(int *)*piVar2;
      FUN_1078_55dc(iVar3);
      iVar5 = FUN_1078_50d6(0,1,iVar3);
      if (iVar5 == 0) {
        iVar5 = *(byte *)(iVar3 + 7) - 0x100;
        if (iVar5 == -0x32 || -iVar5 < 0x32) {
          return;
        }
        *(char *)(iVar3 + 7) = *(char *)(iVar3 + 7) + '2';
        FUN_1068_0000(0xffce,0,*(undefined2 *)*puVar1,0x8d,10,(undefined2 *)&DAT_10d8_425a,
                      (undefined2 *)&DAT_10d8_4ee6);
        iVar5 = FUN_1088_1504(DAT_10d8_4e23,DAT_10d8_4e22,*(undefined1 *)(iVar3 + 0x17),
                              *(undefined1 *)(iVar3 + 0x16));
        if (iVar5 == 0) {
          return;
        }
        puVar7 = local_d4;
        uVar8 = 0x71;
        uVar6 = FUN_1078_5578(0,*(undefined1 *)(iVar3 + 1));
        FUN_1048_4fd4(0,0,0,0x388,uVar6,uVar8,puVar7);
        puVar7 = local_d4;
      }
      else {
        puVar7 = local_54;
        uVar8 = 0x47;
        uVar6 = FUN_1078_5578(0,*(undefined1 *)(iVar3 + 1));
        puVar7 = (undefined1 *)FUN_1048_4fd4(0,0,0,0,uVar6,uVar8,puVar7);
      }
      FUN_1030_00ca(0,puVar7);
    }
  }
  return;
}


