// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1050:0714; signature and types are provisional.
// Calls: [FUN_1010_0bb8, FUN_1058_1d72, FUN_1098_133a, FUN_1088_1998, FUN_1058_1b00, KERNEL::LOCALLOCK, FUN_1088_1aee, FUN_1080_02e4, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1050_0494]

void __stdcall16far FUN_1050_0714(uint param_1,uint param_2,int param_3)

{
  byte bVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  uint uVar5;
  int *piVar6;
  int iVar7;
  int *piVar8;
  uint uVar9;
  undefined2 uVar10;
  
  DAT_10f8_0484 = 1;
  bVar1 = DAT_10f8_4eb7 | 0x80;
  param_3 = param_3 * 0x24;
  iVar3 = *(int *)(param_3 + 0x3d86);
  if (iVar3 != 0) {
    if (iVar3 == 1) {
      DAT_10f8_4eb7 = bVar1;
      iVar3 = FUN_1058_1b00(1,1,0x14);
      if ((iVar3 != 0) && ((DAT_10f8_4eb7 & 8) == 0)) {
        FUN_1058_1d72(0,0x157,0x36a,DAT_10f8_4eae);
        DAT_10f8_4eb7 = DAT_10f8_4eb7 | 8;
        FUN_1088_1aee(1,2,DAT_10f8_4eae);
      }
      if ((DAT_10f8_4eb7 & 0x10) == 0) {
        bVar1 = DAT_10f8_4eb7;
        if ((DAT_10f8_4eb7 & 8) != 0) {
          *(undefined1 *)(DAT_10f8_0096 * 0x24 + 0x3d94) = 0x15;
          bVar1 = DAT_10f8_4eb7;
        }
      }
      else {
        piVar8 = (int *)((undefined2 *)&DAT_10f8_4960)[DAT_10f8_1d64];
        *(uint *)(*(int *)((undefined2 *)&DAT_10f8_4960)[DAT_10f8_1d64] + 4) =
             *(uint *)(*(int *)((undefined2 *)&DAT_10f8_4960)[DAT_10f8_1d64] + 4) & 0x3ff | 0x4c00;
        *(undefined2 *)(*piVar8 + 6) = 0x36b;
        piVar8 = (int *)((undefined2 *)&DAT_10f8_4960)[DAT_10f8_1e24];
        *(uint *)(*(int *)((undefined2 *)&DAT_10f8_4960)[DAT_10f8_1e24] + 4) =
             *(uint *)(*(int *)((undefined2 *)&DAT_10f8_4960)[DAT_10f8_1e24] + 4) & 0x3ff | 0x4c00;
        *(undefined2 *)(*piVar8 + 6) = 0x36b;
        bVar1 = DAT_10f8_4eb7;
      }
      goto LAB_1050_082b;
    }
    if (iVar3 != 4) {
      if ((iVar3 == 7) && ((DAT_10f8_4eb7 & 0x10) == 0)) {
        DAT_10f8_4eb7 = bVar1;
        FUN_1088_1aee(2,3,DAT_10f8_4eae);
        bVar1 = DAT_10f8_4eb7 | 0x10;
      }
      goto LAB_1050_082b;
    }
  }
  DAT_10f8_4eb7 = bVar1;
  FUN_1088_1998();
  bVar1 = DAT_10f8_4eb7;
LAB_1050_082b:
  DAT_10f8_4eb7 = bVar1;
  if (param_2 != 0 || param_1 != 0) {
    if ((DAT_10f8_3cfc <= param_2) && ((param_2 != DAT_10f8_3cfc || (DAT_10f8_3cfa < param_1)))) {
      param_1 = DAT_10f8_3cfa;
      param_2 = DAT_10f8_3cfc;
    }
    if (*(int *)(param_3 + 0x3d86) == 2) {
      uVar4 = FUN_1010_0bb8(DAT_10f8_3cfa - param_1,
                            (DAT_10f8_3cfc - param_2) - (uint)(DAT_10f8_3cfa < param_1),
                            (undefined2 *)&DAT_10f8_4650,0);
      uVar9 = *(int *)(param_3 + 0x3d88) + 10;
      uVar5 = (DAT_10f8_4c60 + 10) * 2;
      uVar5 = (uVar9 + (DAT_10f8_4c60 + 10) * -2 & -(uint)(uVar9 < uVar5)) + uVar5;
      if ((DAT_10f8_4eba != (undefined2 *)0x0) && (*(uint *)*DAT_10f8_4eba < uVar5)) {
        uVar5 = uVar5 - *(uint *)*DAT_10f8_4eba;
        iVar3 = (uVar5 - uVar4 & -(uint)(uVar5 < uVar4)) + uVar4;
        while (iVar3 != 0) {
          FUN_1098_133a();
          iVar3 = iVar3 + -1;
        }
      }
    }
    uVar10 = 0x1010;
    uVar4 = FUN_1010_0bb8(DAT_10f8_3cfa - param_1,
                          (DAT_10f8_3cfc - param_2) - (uint)(DAT_10f8_3cfa < param_1),600,0);
    if (uVar4 != 0) {
      uVar10 = 0x1080;
      FUN_1080_02e4(uVar4,(undefined2 *)&DAT_10f8_4154,(undefined2 *)&DAT_10f8_4de0);
    }
    if (DAT_10f8_4eba != (undefined2 *)0x0) {
      piVar6 = (int *)LOCALLOCK(uVar10,DAT_10f8_4eba);
      iVar3 = *piVar6;
      for (piVar8 = piVar6 + 2; piVar8 < piVar6 + iVar3 + 2; piVar8 = piVar8 + 1) {
        iVar2 = *(int *)*piVar8;
        if ((uVar4 / 10 != 0) && (*(int *)(iVar2 + 2) < *(int *)(iVar2 + 4))) {
          *(int *)(iVar2 + 2) = *(int *)(iVar2 + 2) + uVar4 / 10;
          iVar7 = *(int *)(iVar2 + 2);
          if (*(int *)(iVar2 + 4) < iVar7) {
            iVar7 = *(int *)(iVar2 + 4);
          }
          *(int *)(iVar2 + 2) = iVar7;
        }
        uVar5 = DAT_10f8_3cfc;
        *(uint *)(iVar2 + 0xe) = DAT_10f8_3cfa;
        *(uint *)(iVar2 + 0x10) = uVar5;
      }
      LOCALUNLOCK(0x2cf0,DAT_10f8_4eba);
    }
  }
  DAT_10f8_4eb7 = DAT_10f8_4eb7 & 0x7f;
  DAT_10f8_0484 = 0;
  return;
}


