// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 10a8:3266; signature and types are provisional.
// Calls: [FUN_10a0_1326, FUN_1090_30a4, FUN_10a8_13fe, FUN_1090_2c0c, FUN_1090_0000, FUN_1060_4d72, FUN_1098_1228, FUN_1098_0e20, FUN_1088_1aee, FUN_1090_3108, USER::SETCURSOR, FUN_1048_00ca, GDI::MULDIV, FUN_1058_1fac, FUN_1090_2a66, FUN_1068_00f0]
// Callers: [FUN_10a8_0332]

void __stdcall16far FUN_10a8_3266(int param_1,int param_2)

{
  int *piVar1;
  char *pcVar2;
  uint uVar3;
  int iVar4;
  int *piVar5;
  undefined2 uVar6;
  int unaff_BP;
  undefined2 uVar7;
  undefined1 *puVar8;
  undefined1 local_5a [80];
  int local_a;
  undefined2 *local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  DAT_10f8_4eac = DAT_10f8_3d72;
  SETCURSOR();
  FUN_10a8_13fe(1,&param_1,&param_2);
  uVar3 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xce4);
  if (uVar3 != 0) {
    local_8 = (undefined2 *)((undefined2 *)&DAT_10f8_4960)[uVar3];
    piVar1 = (int *)*(undefined2 *)*local_8;
    if (piVar1 != (int *)0x0) {
      pcVar2 = (char *)*piVar1;
      iVar4 = FUN_1090_2c0c(0,1,pcVar2);
      if ((iVar4 == 0) && (*pcVar2 != '\x10')) {
        piVar5 = (int *)FUN_1098_0e20(0xffff,0xffff,*(undefined2 *)(DAT_10f8_0096 * 0x24 + 0x3d88));
        local_6 = *piVar5;
        uVar6 = MULDIV(0x1098,*(undefined2 *)(*piVar1 + 4),*(undefined2 *)(*piVar1 + 2));
        *(undefined2 *)(*piVar5 + 2) = uVar6;
        if (*(int *)(local_6 + 2) == 0) {
          *(undefined2 *)(local_6 + 2) = 1;
        }
        *(undefined2 *)*local_8 = piVar5;
        *(undefined1 *)(local_6 + 0x16) = (undefined1)param_2;
        *(undefined1 *)(local_6 + 0x17) = (undefined1)param_1;
        FUN_1090_3108(local_6);
        FUN_10a0_1326(1,param_1,param_2);
        FUN_1098_1228(piVar5);
        local_a = *(int *)(*piVar1 + 8);
        if (local_a != 0) {
          FUN_1068_00f0(local_a);
        }
        FUN_1090_2a66(piVar1);
        FUN_1090_0000(piVar1);
        FUN_1058_1fac(piVar1);
      }
      else {
        puVar8 = local_5a;
        uVar7 = 0x47;
        uVar6 = FUN_1090_30a4(0,pcVar2[1]);
        uVar6 = FUN_1060_4d72(0,0,0,0,uVar6,uVar7,puVar8);
        FUN_1048_00ca(0,uVar6);
        if ((pcVar2[1] == 'J') && (DAT_10f8_4d37 == '\0')) {
          FUN_1088_1aee(1,9,DAT_10f8_4eae);
        }
      }
    }
  }
  return;
}


