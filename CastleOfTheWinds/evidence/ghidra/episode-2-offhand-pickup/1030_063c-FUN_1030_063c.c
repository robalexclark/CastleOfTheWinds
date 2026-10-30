// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1030:063c; signature and types are provisional.
// Calls: [KERNEL::LOCALUNLOCK, KERNEL::LOCALLOCK, FUN_1048_4fd4, FUN_1078_5578, FUN_1088_2290, FUN_1030_00ca, FUN_1040_1626, FUN_1088_1504, USER::SETCURSOR, USER::MESSAGEBEEP, FUN_1048_53b2, USER::SHOWCURSOR, FUN_1030_08ca, USER::RELEASECAPTURE, FUN_1088_224e, FUN_1088_2228, FUN_1030_0298]
// Callers: [FUN_1020_04a4]

void __stdcall16far FUN_1030_063c(uint param_1,uint param_2)

{
  int *piVar1;
  int iVar2;
  int iVar3;
  int unaff_BP;
  undefined1 *puVar4;
  undefined2 uVar5;
  undefined2 uVar6;
  undefined2 uVar7;
  undefined2 uVar8;
  undefined1 local_112 [256];
  int local_12;
  int local_10;
  undefined1 *local_e;
  int local_c;
  uint local_a;
  undefined2 local_8;
  int *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  local_10 = 0;
  local_12 = FUN_1088_1504(DAT_10d8_4e23,DAT_10d8_4e22,param_1,param_2);
  if ((((param_2 < DAT_10d8_4cee) || (DAT_10d8_3d06 <= param_2)) || (param_1 < DAT_10d8_3d92)) ||
     (DAT_10d8_4ee4 <= param_1)) {
    MESSAGEBEEP(0x1088,0);
  }
  else {
    RELEASECAPTURE(0x1088);
    DAT_10d8_0098 = 0;
    iVar2 = (param_2 * 0x40 + param_1) * 3;
    puVar4 = (undefined1 *)(iVar2 + 0xcf2);
    local_a = (uint)*(byte *)(iVar2 + 0xcf4);
    piVar1 = local_6;
    if (local_a != 0) {
      piVar1 = (int *)LOCALLOCK(0x32f0,((undefined2 *)&DAT_10d8_4a66)[local_a]);
    }
    uVar5 = 0x32f0;
    if ((*(byte *)(iVar2 + 0xcf3) & 2) != 0) {
      local_10 = 1;
      FUN_1030_0298(0,(-(uint)(local_12 == 0) & 0x22f) + 0x15d);
      iVar3 = FUN_1088_2290(*puVar4);
      if (iVar3 == 0xb) {
        iVar3 = DAT_10d8_02fe;
        local_c = DAT_10d8_02fe;
        if ((*(byte *)(iVar2 + 0xcf3) & 0x10) == 0) {
          local_c = *(int *)((*(byte *)(piVar1 + 2) & 0x7f) * 2 + 0x34c);
          iVar3 = local_c;
        }
      }
      else {
        local_c = FUN_1088_2290(*puVar4);
        if (local_c == 0) {
          local_e = puVar4;
          iVar2 = FUN_1088_2228(*puVar4);
          if (iVar2 == 0) {
            iVar2 = FUN_1088_224e(*local_e);
            iVar3 = 0;
            if (iVar2 != 0) {
              iVar3 = *(int *)(iVar2 * 2 + 0x2c2);
            }
          }
          else {
            iVar3 = *(int *)(iVar2 * 2 + 0x2fa);
          }
        }
        else {
          local_c = *(int *)(local_c * 2 + 0x282);
          iVar3 = local_c;
        }
      }
      uVar5 = 0x1088;
      FUN_1030_0298(0,iVar3);
      if (local_a != 0) {
        if (piVar1[1] != 0) {
          FUN_1030_08ca(piVar1[1]);
        }
        if ((piVar1[3] != 0) && ((*(byte *)((int)piVar1 + 5) & 0xfc) == 0x4c)) {
          FUN_1030_0298(0,piVar1[3]);
        }
      }
    }
    if ((local_a != 0) && (*piVar1 != 0)) {
      uVar5 = 0x1040;
      iVar2 = FUN_1040_1626(0,param_1,param_2,*(undefined2 *)*piVar1);
      if (iVar2 != 0) {
        if (local_10 == 0) {
          FUN_1030_0298(0,(-(uint)(local_12 == 0) & 0x22e) + 0x15d);
        }
        iVar2 = *(int *)*piVar1;
        iVar3 = (*(int *)(iVar2 + 2) * 5) / *(int *)(iVar2 + 4);
        local_10 = 1;
        local_8 = FUN_1078_5578(1,*(undefined1 *)(iVar2 + 1));
        iVar2 = FUN_1048_53b2(local_8);
        if (iVar2 == 0) {
          uVar8 = 0x67;
          uVar6 = *(undefined2 *)(iVar3 * 2 + 0x37c);
          uVar7 = local_8;
        }
        else {
          uVar8 = 0x6e;
          uVar7 = *(undefined2 *)(iVar3 * 2 + 0x37c);
          uVar6 = local_8;
        }
        uVar5 = 0x1048;
        uVar6 = FUN_1048_4fd4(0,0,0,uVar7,uVar6,uVar8,local_112);
        FUN_1030_00ca(0,uVar6);
      }
    }
    if (local_10 == 0) {
      FUN_1030_0298(0,0x1ca);
    }
    uVar6 = uVar5;
    if (local_a != 0) {
      uVar6 = 0x32f0;
      LOCALUNLOCK(uVar5,((undefined2 *)&DAT_10d8_4a66)[local_a]);
    }
    DAT_10d8_4fc4 = DAT_10d8_3d82;
    SETCURSOR(uVar6,DAT_10d8_3d82);
    DAT_10d8_0238 = 0;
    if (DAT_10d8_423c == 0) {
      SHOWCURSOR(0x32f0,0);
    }
  }
  return;
}


