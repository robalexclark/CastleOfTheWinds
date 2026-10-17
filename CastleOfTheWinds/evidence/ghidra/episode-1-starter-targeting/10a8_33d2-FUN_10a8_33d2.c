// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:33d2; signature and types are provisional.
// Calls: [FUN_1090_3108, FUN_1080_0000, FUN_1060_4d72, FUN_10a8_13fe, FUN_1090_30a4, USER::SETCURSOR, FUN_1090_2c0c, FUN_10a0_14ce, FUN_1048_00ca]
// Callers: [FUN_10a8_0332]

void __stdcall16far FUN_10a8_33d2(int param_1,int param_2)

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
  uStack_4 = 0x10f8;
  DAT_10f8_4eac = DAT_10f8_3d72;
  SETCURSOR();
  FUN_10a8_13fe(1,&param_1,&param_2);
  uVar4 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xce4);
  if (uVar4 != 0) {
    puVar1 = (undefined2 *)((undefined2 *)&DAT_10f8_4960)[uVar4];
    piVar2 = (int *)*puVar1;
    if (*piVar2 != 0) {
      iVar3 = *(int *)*piVar2;
      FUN_1090_3108(iVar3);
      iVar5 = FUN_1090_2c0c(0,1,iVar3);
      if (iVar5 == 0) {
        iVar5 = *(byte *)(iVar3 + 6) - 0x100;
        if (iVar5 == -0x32 || -iVar5 < 0x32) {
          return;
        }
        *(char *)(iVar3 + 6) = *(char *)(iVar3 + 6) + '2';
        FUN_1080_0000(0xffce,0,*(undefined2 *)*puVar1,0x8e,10,(undefined2 *)&DAT_10f8_4154,
                      (undefined2 *)&DAT_10f8_4de0);
        iVar5 = FUN_10a0_14ce(DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(iVar3 + 0x17),
                              *(undefined1 *)(iVar3 + 0x16));
        if (iVar5 == 0) {
          return;
        }
        puVar7 = local_d4;
        uVar8 = 0x71;
        uVar6 = FUN_1090_30a4(0,*(undefined1 *)(iVar3 + 1));
        FUN_1060_4d72(0,0,0,0x389,uVar6,uVar8,puVar7);
        puVar7 = local_d4;
      }
      else {
        puVar7 = local_54;
        uVar8 = 0x47;
        uVar6 = FUN_1090_30a4(0,*(undefined1 *)(iVar3 + 1));
        puVar7 = (undefined1 *)FUN_1060_4d72(0,0,0,0,uVar6,uVar8,puVar7);
      }
      FUN_1048_00ca(0,puVar7);
    }
  }
  return;
}


