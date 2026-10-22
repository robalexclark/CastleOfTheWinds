// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1038:0a22; signature and types are provisional.
// Calls: [FUN_1070_1a96, FUN_1010_0bb8, FUN_1080_1d9a, FUN_1068_02e4, KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK]
// Callers: [FUN_1038_07d4]

void __stdcall16far FUN_1038_0a22(uint param_1,uint param_2,int param_3)

{
  int iVar1;
  uint uVar2;
  uint uVar3;
  int *piVar4;
  int iVar5;
  int *piVar6;
  int iVar7;
  undefined2 uVar8;
  
  DAT_10d8_038c = 1;
  DAT_10d8_4fcf = DAT_10d8_4fcf | 0x80;
  param_3 = param_3 * 0x24;
  if (*(int *)(param_3 + 0x3d96) == 0) {
    FUN_1070_1a96();
  }
  if (param_2 != 0 || param_1 != 0) {
    if ((DAT_10d8_3d0c <= param_2) && ((param_2 != DAT_10d8_3d0c || (DAT_10d8_3d0a < param_1)))) {
      param_1 = DAT_10d8_3d0a;
      param_2 = DAT_10d8_3d0c;
    }
    if (*(int *)(param_3 + 0x3d96) == 2) {
      uVar2 = FUN_1010_0bb8(DAT_10d8_3d0a - param_1,
                            (DAT_10d8_3d0c - param_2) - (uint)(DAT_10d8_3d0a < param_1),18000,0);
      uVar3 = (*(int *)(param_3 + 0x3d98) - 10U & -(uint)(*(int *)(param_3 + 0x3d98) + 10U < 0x14))
              + 0x14;
      if ((DAT_10d8_4fd2 != (undefined2 *)0x0) && (*(uint *)*DAT_10d8_4fd2 < uVar3)) {
        uVar3 = uVar3 - *(uint *)*DAT_10d8_4fd2;
        iVar7 = (uVar3 - uVar2 & -(uint)(uVar3 < uVar2)) + uVar2;
        while (iVar7 != 0) {
          FUN_1080_1d9a();
          iVar7 = iVar7 + -1;
        }
      }
    }
    uVar8 = 0x1010;
    uVar2 = FUN_1010_0bb8(DAT_10d8_3d0a - param_1,
                          (DAT_10d8_3d0c - param_2) - (uint)(DAT_10d8_3d0a < param_1),600,0);
    if (uVar2 != 0) {
      uVar8 = 0x1068;
      FUN_1068_02e4(uVar2,(undefined2 *)&DAT_10d8_425a,(undefined2 *)&DAT_10d8_4ee6);
    }
    if (DAT_10d8_4fd2 != (undefined2 *)0x0) {
      piVar4 = (int *)LOCALLOCK(uVar8,DAT_10d8_4fd2);
      iVar7 = *piVar4;
      for (piVar6 = piVar4 + 2; piVar6 < piVar4 + iVar7 + 2; piVar6 = piVar6 + 1) {
        iVar1 = *(int *)*piVar6;
        if ((uVar2 / 10 != 0) && (*(int *)(iVar1 + 2) < *(int *)(iVar1 + 4))) {
          *(int *)(iVar1 + 2) = *(int *)(iVar1 + 2) + uVar2 / 10;
          iVar5 = *(int *)(iVar1 + 2);
          if (*(int *)(iVar1 + 4) < iVar5) {
            iVar5 = *(int *)(iVar1 + 4);
          }
          *(int *)(iVar1 + 2) = iVar5;
        }
        uVar3 = DAT_10d8_3d0c;
        *(uint *)(iVar1 + 0xe) = DAT_10d8_3d0a;
        *(uint *)(iVar1 + 0x10) = uVar3;
      }
      LOCALUNLOCK(0x32f0,DAT_10d8_4fd2);
    }
  }
  DAT_10d8_4fcf = DAT_10d8_4fcf & 0x7f;
  DAT_10d8_038c = 0;
  return;
}


