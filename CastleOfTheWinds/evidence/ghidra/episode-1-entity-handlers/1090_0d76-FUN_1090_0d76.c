// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:0d76; signature and types are provisional.
// Calls: [FUN_10a0_1cc2, FUN_1090_2044, KERNEL::LOCALUNLOCK, FUN_1090_30a4, FUN_1060_4d72, FUN_1058_1178, FUN_1058_0314, KERNEL::LOCALLOCK, FUN_10a0_14ce, FUN_1048_00ca, FUN_1058_1268, FUN_1090_0874]
// Callers: [FUN_1090_07a4]

int __stdcall16far
FUN_1090_0d76(undefined2 param_1,undefined2 param_2,undefined2 param_3,int param_4,int *param_5)

{
  undefined1 uVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  int unaff_BP;
  undefined2 uVar5;
  undefined2 uVar6;
  undefined1 *puVar7;
  int *piVar8;
  undefined1 local_62 [80];
  undefined2 local_12;
  undefined2 local_10;
  int local_e;
  int local_c;
  int local_a;
  uint local_8;
  uint local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  uVar5 = 0x2cf0;
  piVar8 = param_5;
  iVar3 = LOCALLOCK();
  local_c = (uint)*(byte *)(iVar3 + 1) * 0x12 + 0xbd;
  uVar1 = *(undefined1 *)(iVar3 + 0x16);
  local_6 = (uint)*(byte *)(iVar3 + 0x17);
  local_e = 0;
  if (param_4 == 1) {
    local_8 = FUN_1058_1178(local_6,uVar1,DAT_10f8_4d1d,DAT_10f8_4d1c);
    uVar5 = 0x10a0;
    local_a = FUN_10a0_14ce(local_6,uVar1,DAT_10f8_4d1d,DAT_10f8_4d1c);
    if ((((*(uint *)(iVar3 + 10) & 0x201) == 0) &&
        (uVar5 = 0x1090, local_8 < *(byte *)(local_c + 4))) && (local_a != 0)) {
      uVar5 = 0x1058;
      iVar4 = FUN_1058_0314(2);
      if (iVar4 != 0) {
        *(byte *)(iVar3 + 10) = *(byte *)(iVar3 + 10) | 1;
      }
    }
    uVar2 = DAT_10f8_3cfc;
    if (((*(uint *)(iVar3 + 0x10) <= DAT_10f8_3cfc) &&
        ((*(uint *)(iVar3 + 0x10) < DAT_10f8_3cfc || (*(uint *)(iVar3 + 0xe) < DAT_10f8_3cfa)))) &&
       ((*(byte *)(iVar3 + 10) & 1) != 0)) {
      *(undefined1 *)(*param_5 + 0x1a) = 0;
      uVar5 = 0x1090;
      if ((local_8 < *(byte *)(local_c + 4)) && (local_a != 0)) {
        uVar5 = 0x1058;
        iVar4 = FUN_1058_1268(local_6,uVar1);
        if (((iVar4 != 0) || ((*(byte *)(iVar3 + 10) & 0x80) != 0)) && (*(int *)(iVar3 + 0x1e) != 0)
           ) {
          uVar5 = 0x1058;
          iVar4 = FUN_1058_0314(3);
          if (iVar4 != 0) {
            local_12 = 0x3f02;
            local_10 = 0x6600;
            uVar5 = 0x10a0;
            FUN_10a0_1cc2(iVar3);
            FUN_1090_2044(1,&local_12,iVar3);
            *(int *)(iVar3 + 0x1e) = *(int *)(iVar3 + 0x1e) + -1;
            local_e = 1;
          }
        }
      }
LAB_1090_0ebd:
      LOCALUNLOCK(uVar5,param_5,piVar8);
      if (local_e != 0) {
        return local_e;
      }
      iVar3 = FUN_1090_0874(param_1,param_2,param_3,param_4,param_5);
      return iVar3;
    }
    *(uint *)(iVar3 + 0xe) = DAT_10f8_3cfa;
    *(uint *)(iVar3 + 0x10) = uVar2;
  }
  else if (param_4 == 2) {
    puVar7 = local_62;
    uVar6 = 0x1d;
    uVar5 = FUN_1090_30a4(0,*(undefined1 *)(iVar3 + 1));
    uVar6 = FUN_1060_4d72(0,0,0,0,uVar5,uVar6,puVar7);
    uVar5 = 0x1048;
    FUN_1048_00ca(0,uVar6);
  }
  else if (param_4 == 3) goto LAB_1090_0ebd;
  LOCALUNLOCK(uVar5,param_5,piVar8);
  return 0;
}


