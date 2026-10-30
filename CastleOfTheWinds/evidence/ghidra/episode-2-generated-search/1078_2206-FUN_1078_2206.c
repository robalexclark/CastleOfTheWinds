// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:2206; signature and types are provisional.
// Calls: [FUN_1040_1176, FUN_1048_4fd4, FUN_1050_00a8, FUN_1050_17b0, FUN_1030_00ca, FUN_1078_5578, KERNEL::LOCALLOCK, FUN_1040_031a, FUN_1078_5262, KERNEL::LOCALUNLOCK, FUN_1078_1142, FUN_1050_0000, FUN_1050_06d2, FUN_1050_0162, FUN_1050_1b10, FUN_1058_20aa, FUN_1078_499e, FUN_1030_0298, FUN_1050_0066, FUN_1088_1504]
// Callers: [FUN_1078_0ed4]

int __stdcall16far
FUN_1078_2206(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  int *piVar1;
  int iVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  undefined2 uVar6;
  int unaff_BP;
  uint uVar7;
  uint uVar8;
  uint uVar9;
  uint uVar10;
  undefined2 uVar11;
  int iVar12;
  undefined1 *puVar13;
  int *piVar14;
  undefined1 local_60 [80];
  int local_10;
  int local_e;
  int local_c;
  uint local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  uVar7 = 0x32f0;
  uVar10 = 0x221d;
  piVar14 = param_5;
  iVar2 = LOCALLOCK();
  local_c = (uint)*(byte *)(iVar2 + 1) * 0x12 + 0xbd;
  local_8 = (uint)*(byte *)(iVar2 + 0x16);
  local_a = (uint)*(byte *)(iVar2 + 0x17);
  local_10 = 0;
  local_e = iVar2;
  if (param_4 == 0) {
    uVar8 = 0x1050;
    iVar2 = FUN_1050_00a8(piVar14);
    *(int *)(local_e + 8) = iVar2;
    if (iVar2 != 0) {
      uVar8 = 0x1050;
      iVar2 = FUN_1050_1b10();
      if (iVar2 != 0) {
        FUN_1050_0162(0,0xffff,*(undefined2 *)(local_e + 8),iVar2);
        uVar8 = 0x1050;
        iVar5 = FUN_1050_0000(1);
        if (iVar5 != 0) {
          uVar6 = 1;
          iVar12 = iVar5;
          iVar3 = FUN_1040_031a(100);
          FUN_1058_20aa(iVar3 + 10,0,uVar6,iVar12);
          FUN_1050_17b0(iVar2,iVar5);
          uVar6 = 2;
          iVar12 = iVar5;
          iVar3 = FUN_1040_031a(10);
          FUN_1058_20aa(iVar3 + 10,0,uVar6,iVar12);
          FUN_1050_17b0(iVar2,iVar5);
          uVar8 = 0x1050;
          FUN_1050_0066(iVar5);
        }
      }
    }
    goto LAB_1078_2502;
  }
  if (param_4 == 1) {
    uVar4 = FUN_1040_1176(local_a,local_8,DAT_10d8_4e23,DAT_10d8_4e22);
    uVar10 = (uint)DAT_10d8_4e23;
    uVar8 = 0x1088;
    local_6 = FUN_1088_1504(local_a,local_8,uVar10,DAT_10d8_4e22);
    if ((((*(uint *)(iVar2 + 10) & 0x201) == 0) && (uVar8 = 0x1078, uVar4 < *(byte *)(local_c + 4)))
       && (local_6 != 0)) {
      uVar10 = 0x1078;
      uVar8 = 0x1040;
      iVar5 = FUN_1040_031a(2);
      if (iVar5 != 0) {
        *(byte *)(iVar2 + 10) = *(byte *)(iVar2 + 10) | 1;
      }
    }
    uVar7 = DAT_10d8_3d0c;
    if (((DAT_10d8_3d0c < *(uint *)(iVar2 + 0x10)) ||
        ((DAT_10d8_3d0c <= *(uint *)(iVar2 + 0x10) && (DAT_10d8_3d0a <= *(uint *)(iVar2 + 0xe)))))
       || ((*(byte *)(iVar2 + 10) & 1) == 0)) {
      *(uint *)(iVar2 + 0xe) = DAT_10d8_3d0a;
      *(uint *)(iVar2 + 0x10) = uVar7;
      goto LAB_1078_2502;
    }
    *(undefined1 *)(*param_5 + 0x1a) = 0;
    uVar9 = uVar8;
    if (((*(byte *)(iVar2 + 0x1e) & 1) == 0) && (uVar4 == 1)) {
      uVar7 = 0x1040;
      iVar5 = FUN_1040_031a(2);
      uVar9 = uVar7;
      uVar10 = uVar8;
      if (iVar5 == 0) goto LAB_1078_23d8;
      uVar10 = 0x1040;
      iVar5 = FUN_1078_5262(iVar2);
      if (iVar5 != 0) {
        if (iVar5 != 1) {
          uVar10 = uVar7;
          if (*(int *)(iVar2 + 8) == 0) {
            uVar10 = 0x1050;
            uVar6 = FUN_1050_00a8();
            *(undefined2 *)(iVar2 + 8) = uVar6;
          }
          if (*(int *)(iVar2 + 8) == 0) {
            uVar7 = 0x1050;
            FUN_1050_0066(iVar5);
          }
          else {
            uVar10 = *(uint *)(iVar2 + 8);
            uVar7 = 0x1050;
            FUN_1050_0162(0,0xffff,uVar10,iVar5);
          }
        }
        *(byte *)(iVar2 + 0x1e) = *(byte *)(iVar2 + 0x1e) | 1;
      }
LAB_1078_23c2:
      uVar8 = DAT_10d8_3d0c;
      *(uint *)(iVar2 + 0xe) = DAT_10d8_3d0a;
      *(uint *)(iVar2 + 0x10) = uVar8;
      local_10 = 1;
    }
    else {
LAB_1078_23d8:
      uVar7 = uVar9;
      if (((*(byte *)(iVar2 + 0x1e) & 3) == 1) && (uVar4 == 1)) {
        uVar7 = 0x1040;
        iVar5 = FUN_1040_031a(3);
        uVar10 = uVar9;
        if (iVar5 == 0) {
          uVar7 = 0x1030;
          FUN_1030_0298(1,0x2d1);
          uVar10 = 8;
          FUN_1078_499e(8,iVar2);
          *(byte *)(iVar2 + 0x1e) = *(byte *)(iVar2 + 0x1e) | 2;
          *(undefined2 *)(iVar2 + 0x20) = 0x2d0;
          goto LAB_1078_23c2;
        }
      }
      if ((*(byte *)(iVar2 + 0x1e) & 2) != 0) {
        piVar1 = (int *)(iVar2 + 0x20);
        *piVar1 = *piVar1 + -1;
        if (*piVar1 == 0) {
          uVar6 = 0x32f0;
          iVar5 = LOCALLOCK(uVar7,*(undefined2 *)(iVar2 + 8));
          uVar10 = iVar5 + 0x2d;
          local_a = iVar5 + *(int *)(iVar5 + 0x24) * 5 + 0x28;
          if (uVar10 < local_a) {
            local_8 = ((local_a - uVar10) + 4) / 5;
            local_6 = uVar10;
            do {
              uVar11 = *(undefined2 *)(iVar5 + 0x30);
              FUN_1050_06d2(0xffff,*(undefined2 *)(local_e + 8),uVar11);
              uVar6 = 0x1050;
              FUN_1050_0066(uVar11);
              local_8 = local_8 - 1;
            } while (local_8 != 0);
            local_8 = 0;
            iVar2 = local_e;
          }
          uVar10 = *(uint *)(iVar2 + 8);
          uVar7 = 0x32f0;
          LOCALUNLOCK(uVar6,uVar10);
          *(undefined2 *)(iVar2 + 0x1e) = 0;
        }
      }
    }
LAB_1078_24d8:
    LOCALUNLOCK(uVar7,param_5,uVar10);
    if (local_10 == 0) {
      local_10 = FUN_1078_1142(param_1,param_2,param_3,param_4,param_5);
    }
  }
  else {
    if (param_4 == 2) {
      puVar13 = local_60;
      uVar11 = 0x1d;
      uVar6 = FUN_1078_5578(0,*(undefined1 *)(iVar2 + 1));
      uVar6 = FUN_1048_4fd4(0,0,0,0,uVar6,uVar11,puVar13);
      FUN_1030_00ca(0,uVar6);
      uVar8 = 0x1030;
    }
    else {
      uVar8 = uVar7;
      if (param_4 == 3) goto LAB_1078_24d8;
    }
LAB_1078_2502:
    LOCALUNLOCK(uVar8,param_5);
    local_10 = 0;
  }
  return local_10;
}


