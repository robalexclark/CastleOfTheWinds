// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:2ffe; signature and types are provisional.
// Calls: [FUN_1080_0000, FUN_1060_4d72, FUN_10a8_13fe, FUN_1090_30a4, USER::SETCURSOR, FUN_1090_2c0c, FUN_1088_1aee, FUN_10a0_14ce, FUN_1048_00ca]
// Callers: [FUN_10a8_0332]

void __stdcall16far FUN_10a8_2ffe(int param_1,int param_2)

{
  undefined2 *puVar1;
  int *piVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  undefined2 uVar6;
  int unaff_BP;
  undefined2 uVar7;
  undefined1 *puVar8;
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
      iVar5 = FUN_1090_2c0c(0x200,0,iVar3);
      if (iVar5 == 0) {
        iVar5 = FUN_10a0_14ce(DAT_10f8_4d1d,DAT_10f8_4d1c,*(undefined1 *)(iVar3 + 0x17),
                              *(undefined1 *)(iVar3 + 0x16));
        if (iVar5 != 0) {
          puVar8 = local_d4;
          uVar7 = 0x71;
          uVar6 = FUN_1090_30a4(0,*(undefined1 *)(iVar3 + 1));
          FUN_1060_4d72(0,0,0,0x386,uVar6,uVar7,puVar8);
          FUN_1048_00ca(0,local_d4);
        }
        *(byte *)(iVar3 + 10) = *(byte *)(iVar3 + 10) & 0xfe;
        *(byte *)(iVar3 + 0xb) = *(byte *)(iVar3 + 0xb) | 2;
        FUN_1080_0000(0,0,*(undefined2 *)*puVar1,0x8c,10,(undefined2 *)&DAT_10f8_4154,
                      (undefined2 *)&DAT_10f8_4de0);
      }
      else {
        puVar8 = local_54;
        uVar7 = 0x47;
        uVar6 = FUN_1090_30a4(0,*(undefined1 *)(iVar3 + 1));
        uVar6 = FUN_1060_4d72(0,0,0,0,uVar6,uVar7,puVar8);
        FUN_1048_00ca(0,uVar6);
        if ((*(char *)(iVar3 + 1) == 'J') && (DAT_10f8_4d37 == '\0')) {
          FUN_1088_1aee(1,9,DAT_10f8_4eae);
        }
      }
    }
  }
  return;
}


