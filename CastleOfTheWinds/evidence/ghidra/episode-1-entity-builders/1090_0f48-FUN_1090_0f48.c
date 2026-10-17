// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:0f48; signature and types are provisional.
// Calls: [FUN_1058_0314, KERNEL::LOCALUNLOCK, FUN_1068_0572, FUN_1060_4d72, KERNEL::LOCALLOCK, FUN_1058_1178, FUN_1048_00ca, FUN_1090_2044, FUN_1090_0874, FUN_10a0_14ce, FUN_1090_30a4]
// Callers: [FUN_1090_07a4]

int __stdcall16far
FUN_1090_0f48(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  uint *puVar1;
  uint uVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  int unaff_BP;
  uint *puVar6;
  undefined2 uVar7;
  undefined2 unaff_SS;
  uint uVar8;
  undefined2 uVar9;
  undefined1 *puVar10;
  int *piVar11;
  undefined1 local_64 [80];
  uint local_14;
  uint local_12;
  int local_10;
  int local_e;
  int local_c;
  uint local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  uVar7 = 0x2cf0;
  uVar8 = 0xf5f;
  piVar11 = param_5;
  iVar3 = LOCALLOCK();
  local_c = (uint)*(byte *)(iVar3 + 1) * 0x12 + 0xbd;
  uVar4 = (uint)*(byte *)(iVar3 + 0x16);
  local_8 = (uint)*(byte *)(iVar3 + 0x17);
  local_10 = 0;
  if (param_4 == 1) {
    local_a = FUN_1058_1178(local_8,uVar4,DAT_10f8_4d1d,DAT_10f8_4d1c);
    uVar8 = (uint)DAT_10f8_4d1d;
    uVar7 = 0x10a0;
    local_e = FUN_10a0_14ce(local_8,uVar4,uVar8,DAT_10f8_4d1c);
    if ((((*(byte *)(iVar3 + 10) & 1) == 0) && (uVar7 = 0x1090, local_a < *(byte *)(local_c + 4)))
       && (local_e != 0)) {
      uVar8 = 0x1090;
      uVar7 = 0x1058;
      iVar5 = FUN_1058_0314(2);
      if (iVar5 != 0) {
        *(byte *)(iVar3 + 10) = *(byte *)(iVar3 + 10) | 1;
      }
    }
    uVar2 = DAT_10f8_3cfc;
    if (((*(uint *)(iVar3 + 0x10) <= DAT_10f8_3cfc) &&
        ((*(uint *)(iVar3 + 0x10) < DAT_10f8_3cfc || (*(uint *)(iVar3 + 0xe) < DAT_10f8_3cfa)))) &&
       ((*(byte *)(iVar3 + 10) & 1) != 0)) {
      local_6 = (uint)*(byte *)((uVar4 * 0x40 + local_8) * 3 + 0xce4);
      *(undefined1 *)(*param_5 + 0x1a) = 0;
      if (local_6 != 0) {
        puVar6 = (undefined2 *)&DAT_10f8_4960 + local_6;
        uVar9 = 0x2cf0;
        iVar5 = LOCALLOCK(uVar7,*puVar6,piVar11);
        if (*(int *)(iVar5 + 2) != 0) {
          if (*(int *)(iVar3 + 8) == 0) {
            *(undefined2 *)(iVar3 + 8) = *(undefined2 *)(iVar5 + 2);
          }
          else {
            uVar9 = 0x1068;
            FUN_1068_0572(*(undefined2 *)(iVar3 + 8),*(undefined2 *)(iVar5 + 2));
          }
          *(undefined2 *)(iVar5 + 2) = 0;
        }
        uVar8 = *puVar6;
        uVar7 = 0x2cf0;
        LOCALUNLOCK(uVar9,uVar8);
      }
      if (local_a == 1) {
        uVar7 = 0x1058;
        iVar5 = FUN_1058_0314(3);
        if ((iVar5 == 0) && (DAT_10f8_4944 == 0)) {
          puVar6 = &local_14;
          for (iVar5 = 4; iVar5 != 0; iVar5 = iVar5 + -1) {
            puVar1 = puVar6;
            puVar6 = (uint *)((int)puVar6 + 1);
            *(undefined1 *)puVar1 = 0;
          }
          local_10 = 1;
          local_14 = local_14 & 0x1ff | 0x4201;
          local_12 = local_12 & 0xf1ff | 0x100;
          FUN_1090_2044(1,&local_14,iVar3);
        }
      }
LAB_1090_10b7:
      LOCALUNLOCK(uVar7,param_5,uVar8);
      if (local_10 != 0) {
        return local_10;
      }
      iVar3 = FUN_1090_0874(param_1,param_2,param_3,param_4,param_5);
      return iVar3;
    }
    *(uint *)(iVar3 + 0xe) = DAT_10f8_3cfa;
    *(uint *)(iVar3 + 0x10) = uVar2;
  }
  else if (param_4 == 2) {
    puVar10 = local_64;
    uVar9 = 0x1d;
    uVar7 = FUN_1090_30a4(0,*(undefined1 *)(iVar3 + 1));
    uVar9 = FUN_1060_4d72(0,0,0,0,uVar7,uVar9,puVar10);
    uVar7 = 0x1048;
    FUN_1048_00ca(0,uVar9);
  }
  else if (param_4 == 3) goto LAB_1090_10b7;
  LOCALUNLOCK(uVar7,param_5);
  return 0;
}


