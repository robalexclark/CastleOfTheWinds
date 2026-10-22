// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:0162; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::LOCALREALLOC, FUN_1050_184a, FUN_1050_1cfc, FUN_1030_0298, FUN_1050_044a, FUN_1050_04d4, FUN_1050_0326, FUN_1050_17b0, FUN_1050_0614, KERNEL::LOCALUNLOCK, FUN_1050_0066, FUN_1060_0000]
// Callers: [FUN_1020_0af6, FUN_1050_0ab2, FUN_10b8_0000, FUN_1028_181c, FUN_1058_0a58, FUN_1020_0e2e, FUN_1070_08a6, FUN_1008_3168, FUN_10c8_0ed2, FUN_1080_1880, FUN_1038_1da4, FUN_1058_0470, FUN_1040_18f4, FUN_1038_2012, FUN_1038_24ce, FUN_1078_2206, FUN_1050_0572, FUN_1070_0a1a]

int __stdcall16far FUN_1050_0162(int param_1,int param_2,int param_3,int *param_4)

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
  uStack_4 = 0x10d8;
  iVar4 = param_3;
  local_8 = (char *)LOCALLOCK();
  if ((*local_8 == '\x10') && (local_8[1] == '\r')) {
    LOCALUNLOCK(0x32f0,param_3,iVar4);
    pcVar2 = (char *)*param_4;
    if (*pcVar2 == '\x12') {
      local_6 = (byte *)FUN_1050_17b0(param_3,param_4);
      if (local_6 != (byte *)0x0) {
        FUN_1050_0066(param_4);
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
    FUN_1050_184a(param_3,param_4);
    return 0;
  }
  uVar3 = 0x1060;
  FUN_1060_0000(&local_12,&local_e,param_4);
  if (((param_1 == 0) ||
      (iVar1 = FUN_1050_0326(local_12,local_10,local_e,local_c,param_3), iVar1 != 0)) &&
     (((*(byte *)(*param_4 + 9) & 0x80) == 0 || (iVar1 = FUN_1050_04d4(param_3,param_4), iVar1 == 0)
      ))) {
    if (param_2 == -1) {
      pcVar2 = local_8;
      if (*(int *)(local_8 + 0x24) == *(int *)(local_8 + 0x26)) {
        if ((local_8[9] & 0x40U) != 0) goto LAB_1050_01f7;
        iVar1 = *(int *)(local_8 + 0x24);
        LOCALUNLOCK(0x1060,param_3,iVar4);
        iVar4 = param_3;
        param_3 = LOCALREALLOC(0x32f0,0x42,(iVar1 + 10) * 5);
        if (param_3 == 0) {
          return 0;
        }
        uVar3 = 0x32f0;
        pcVar2 = (char *)LOCALLOCK(0x32f0,param_3,iVar4);
        *(int *)(pcVar2 + 0x26) = *(int *)(pcVar2 + 0x26) + 2;
      }
      *(int **)(pcVar2 + *(int *)(pcVar2 + 0x24) * 5 + 0x2b) = param_4;
      *(int *)(pcVar2 + 0x24) = *(int *)(pcVar2 + 0x24) + 1;
LAB_1050_02e3:
      FUN_1050_044a(&local_a,1,local_12,local_10,local_e,local_c,param_3);
      if ((*(byte *)(*param_4 + 9) & 0x80) != 0) {
        *(int *)(*param_4 + 10) = param_3;
      }
      if (local_a != 0) {
        FUN_1050_1cfc();
      }
      LOCALUNLOCK(uVar3,param_3);
      return 1;
    }
    local_6 = (byte *)(local_8 + param_2 * 5 + 0x28);
    iVar1 = FUN_1050_0614(0,param_2,*param_4,local_8);
    if (iVar1 == 0) {
      uVar3 = 0x1030;
      FUN_1030_0298(1,0x268);
    }
    else if (((*local_6 & 0x80) == 0) || ((*(byte *)(*param_4 + 9) & 0x40) == 0)) {
      *(int **)(local_6 + 3) = param_4;
      goto LAB_1050_02e3;
    }
  }
LAB_1050_01f7:
  LOCALUNLOCK(uVar3,param_3,iVar4);
  return 0;
}


