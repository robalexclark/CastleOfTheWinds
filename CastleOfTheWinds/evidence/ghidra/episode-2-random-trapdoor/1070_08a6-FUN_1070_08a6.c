// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1070:08a6; signature and types are provisional.
// Calls: [FUN_1040_031a, FUN_1050_0162, FUN_1050_00a8, FUN_1050_07c0]
// Callers: [FUN_1070_07bc]

int __stdcall16far FUN_1070_08a6(int param_1)

{
  byte *pbVar1;
  int iVar2;
  int iVar3;
  int *piVar4;
  char *pcVar5;
  uint uVar6;
  uint local_8;
  uint local_6;
  
  pbVar1 = (byte *)(param_1 * 0x16 + 0xb2);
  iVar2 = FUN_1050_00a8();
  if (iVar2 != 0) {
    if ((param_1 == 0) || (param_1 == 6)) {
      pcVar5 = (char *)s_John_Doe_10d8_01b7 + 3;
      local_6 = 0;
      do {
        piVar4 = (int *)FUN_1050_07c0(*(undefined2 *)(pcVar5 + 2),pcVar5[1],*pcVar5,1);
        if (piVar4 == (int *)0x0) {
          return iVar2;
        }
        *(byte *)(*piVar4 + 9) = *(byte *)(*piVar4 + 9) | 1;
        iVar3 = FUN_1050_0162(0,0xffff,iVar2,piVar4);
        if (iVar3 == 0) {
          return iVar2;
        }
        pcVar5 = pcVar5 + 4;
        local_6 = local_6 + 1;
      } while (local_6 < 3);
    }
    else if ((param_1 == 1) || (param_1 == 7)) {
      pcVar5 = (char *)s_XXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXX_10d8_0010 + 0x54;
      local_6 = 0;
      do {
        piVar4 = (int *)FUN_1050_07c0(*(undefined2 *)(pcVar5 + 2),pcVar5[1],*pcVar5,1);
        if (piVar4 == (int *)0x0) {
          return iVar2;
        }
        *(byte *)(*piVar4 + 9) = *(byte *)(*piVar4 + 9) | 1;
        iVar3 = FUN_1050_0162(0,0xffff,iVar2,piVar4);
        if (iVar3 == 0) {
          return iVar2;
        }
        pcVar5 = pcVar5 + 4;
        local_6 = local_6 + 1;
      } while (local_6 < 3);
    }
    local_8 = 0;
    do {
      if ((*pbVar1 != 0) && (uVar6 = 0, *pbVar1 != 0)) {
        do {
          iVar3 = FUN_1040_031a(0xf);
          piVar4 = (int *)FUN_1050_07c0(2,0,local_8,iVar3 + 1);
          if (piVar4 == (int *)0x0) {
            return iVar2;
          }
          *(byte *)(*piVar4 + 9) = *(byte *)(*piVar4 + 9) | 1;
          iVar3 = FUN_1050_0162(0,0xffff,iVar2,piVar4);
          if (iVar3 == 0) {
            return iVar2;
          }
          uVar6 = uVar6 + 1;
        } while (uVar6 < *pbVar1);
      }
      pbVar1 = pbVar1 + 1;
      local_8 = local_8 + 1;
    } while (local_8 < 0x16);
  }
  return iVar2;
}


