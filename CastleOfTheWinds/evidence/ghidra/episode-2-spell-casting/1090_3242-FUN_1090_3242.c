// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:3242; signature and types are provisional.
// Calls: [FUN_1050_00f0, USER::SETCURSOR, FUN_1080_1c88, FUN_1080_1880, FUN_1078_50d6, FUN_1078_5578, FUN_1048_4fd4, FUN_1078_0000, FUN_1040_1faa, GDI::MULDIV, FUN_1090_13fe, FUN_1088_135c, FUN_1078_55dc, FUN_1030_00ca, FUN_1078_4f30]
// Callers: [FUN_1090_0332]

void __stdcall16far FUN_1090_3242(int param_1,int param_2)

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
  uStack_4 = 0x10d8;
  DAT_10d8_4fc4 = DAT_10d8_3d82;
  SETCURSOR();
  FUN_1090_13fe(1,&param_1,&param_2);
  uVar3 = (uint)*(byte *)((param_2 * 0x40 + param_1) * 3 + 0xcf4);
  if (uVar3 != 0) {
    local_8 = (undefined2 *)((undefined2 *)&DAT_10d8_4a66)[uVar3];
    piVar1 = (int *)*(undefined2 *)*local_8;
    if (piVar1 != (int *)0x0) {
      pcVar2 = (char *)*piVar1;
      iVar4 = FUN_1078_50d6(0,1,pcVar2);
      if ((iVar4 == 0) && (*pcVar2 != '\x10')) {
        piVar5 = (int *)FUN_1080_1880(0xffff,0xffff,*(undefined2 *)(DAT_10d8_0096 * 0x24 + 0x3d98));
        local_6 = *piVar5;
        uVar6 = MULDIV(0x1080,*(undefined2 *)(*piVar1 + 4),*(undefined2 *)(*piVar1 + 2));
        *(undefined2 *)(*piVar5 + 2) = uVar6;
        if (*(int *)(local_6 + 2) == 0) {
          *(undefined2 *)(local_6 + 2) = 1;
        }
        *(undefined2 *)*local_8 = piVar5;
        *(undefined1 *)(local_6 + 0x16) = (undefined1)param_2;
        *(undefined1 *)(local_6 + 0x17) = (undefined1)param_1;
        FUN_1078_55dc(local_6);
        FUN_1088_135c(1,param_1,param_2);
        FUN_1080_1c88(piVar5);
        local_a = *(int *)(*piVar1 + 8);
        if (local_a != 0) {
          FUN_1050_00f0(local_a);
        }
        FUN_1078_4f30(piVar1);
        FUN_1078_0000(piVar1);
        FUN_1040_1faa(piVar1);
      }
      else {
        puVar8 = local_5a;
        uVar7 = 0x47;
        uVar6 = FUN_1078_5578(0,pcVar2[1]);
        uVar6 = FUN_1048_4fd4(0,0,0,0,uVar6,uVar7,puVar8);
        FUN_1030_00ca(0,uVar6);
      }
    }
  }
  return;
}


