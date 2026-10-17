// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1068:0162; signature and types are provisional.
// Calls: [FUN_1068_0614, FUN_1048_0298, FUN_1068_0326, FUN_1068_179a, FUN_1068_0066, FUN_1068_044a, KERNEL::LOCALLOCK, FUN_1078_0000, FUN_1068_1834, KERNEL::LOCALUNLOCK, KERNEL::LOCALREALLOC, FUN_1068_1ce4, FUN_1068_04d4]
// Callers: [FUN_10d8_0000, FUN_1050_1b90, FUN_10f0_0000, FUN_1058_18f6, FUN_1090_1140, FUN_1088_090e, FUN_1070_0470, FUN_1008_3168, FUN_1040_17f8, FUN_1038_0e2e, FUN_1088_07ee, FUN_1068_0572, FUN_1050_224c, FUN_1038_0af6, FUN_1070_0a58, FUN_1020_0ed0, FUN_1098_0e20]

int __stdcall16far FUN_1068_0162(int param_1,int param_2,int param_3,int *param_4)

{
  int iVar1;
  char *pcVar2;
  int unaff_BP;
  undefined2 uVar3;
  int iVar4;
  undefined2 local_12;
  undefined2 local_10;
  undefined2 local_e;
  undefined2 local_c;
  int local_a;
  char *local_8;
  byte *local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10f8;
  iVar4 = param_3;
  local_8 = (char *)LOCALLOCK();
  if ((*local_8 == '\x10') && (local_8[1] == '\r')) {
    LOCALUNLOCK(0x2cf0,param_3,iVar4);
    pcVar2 = (char *)*param_4;
    if (*pcVar2 == '\x12') {
      local_6 = (byte *)FUN_1068_179a(param_3,param_4);
      if (local_6 != (byte *)0x0) {
        FUN_1068_0066(param_4);
        return (int)local_6;
      }
      return 0;
    }
    if (*pcVar2 != '\x10') {
      return 0;
    }
    if (pcVar2[1] != '\r') {
      return 0;
    }
    FUN_1068_1834(param_3,param_4);
    return 0;
  }
  uVar3 = 0x1078;
  FUN_1078_0000(&local_12,&local_e,param_4);
  if (((param_1 == 0) ||
      (iVar1 = FUN_1068_0326(local_12,local_10,local_e,local_c,param_3), iVar1 != 0)) &&
     (((*(byte *)(*param_4 + 9) & 0x80) == 0 || (iVar1 = FUN_1068_04d4(param_3,param_4), iVar1 == 0)
      ))) {
    if (param_2 == -1) {
      pcVar2 = local_8;
      if (*(int *)(local_8 + 0x24) == *(int *)(local_8 + 0x26)) {
        if ((local_8[9] & 0x40U) != 0) goto LAB_1068_01f7;
        iVar1 = *(int *)(local_8 + 0x24);
        LOCALUNLOCK(0x1078,param_3,iVar4);
        iVar4 = param_3;
        param_3 = LOCALREALLOC(0x2cf0,0x42,(iVar1 + 10) * 5);
        if (param_3 == 0) {
          return 0;
        }
        uVar3 = 0x2cf0;
        pcVar2 = (char *)LOCALLOCK(0x2cf0,param_3,iVar4);
        *(int *)(pcVar2 + 0x26) = *(int *)(pcVar2 + 0x26) + 2;
      }
      *(int **)(pcVar2 + *(int *)(pcVar2 + 0x24) * 5 + 0x2b) = param_4;
      *(int *)(pcVar2 + 0x24) = *(int *)(pcVar2 + 0x24) + 1;
LAB_1068_02e3:
      FUN_1068_044a(&local_a,1,local_12,local_10,local_e,local_c,param_3);
      if ((*(byte *)(*param_4 + 9) & 0x80) != 0) {
        *(int *)(*param_4 + 10) = param_3;
      }
      if (local_a != 0) {
        FUN_1068_1ce4();
      }
      LOCALUNLOCK(uVar3,param_3);
      return 1;
    }
    local_6 = (byte *)(local_8 + param_2 * 5 + 0x28);
    iVar1 = FUN_1068_0614(0,param_2,*param_4,local_8);
    if (iVar1 == 0) {
      uVar3 = 0x1048;
      FUN_1048_0298(1,0x268);
    }
    else if (((*local_6 & 0x80) == 0) || ((*(byte *)(*param_4 + 9) & 0x40) == 0)) {
      *(int **)(local_6 + 3) = param_4;
      goto LAB_1068_02e3;
    }
  }
LAB_1068_01f7:
  LOCALUNLOCK(uVar3,param_3,iVar4);
  return 0;
}


