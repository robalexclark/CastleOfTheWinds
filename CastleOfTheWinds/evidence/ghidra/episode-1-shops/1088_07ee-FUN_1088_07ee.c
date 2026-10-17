// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1088:07ee; signature and types are provisional.
// Calls: [FUN_1068_0162, FUN_1058_0314, FUN_1068_07c2, FUN_1068_00a8]
// Callers: [FUN_1088_0704]

int __stdcall16far FUN_1088_07ee(int param_1)

{
  byte *pbVar1;
  int iVar2;
  int *piVar3;
  int iVar4;
  char *pcVar5;
  uint uVar6;
  bool bVar7;
  uint local_8;
  uint local_6;
  
  pbVar1 = (byte *)(param_1 * 0x16 + 0xa2);
  iVar2 = FUN_1068_00a8();
  if (iVar2 != 0) {
    bVar7 = DAT_10f8_0096 == 0;
    if (param_1 == 0) {
      pcVar5 = (char *)s_Victorious_this_day___d__d__d_10f8_017b + 3;
      local_6 = 0;
      do {
        piVar3 = (int *)FUN_1068_07c2(*(undefined2 *)(pcVar5 + 2),pcVar5[1],*pcVar5,1);
        if (piVar3 == (int *)0x0) {
          return iVar2;
        }
        *(byte *)(*piVar3 + 9) = *(byte *)(*piVar3 + 9) | 1;
        iVar4 = FUN_1068_0162(0,0xffff,iVar2,piVar3);
        if (iVar4 == 0) {
          return iVar2;
        }
        pcVar5 = pcVar5 + 4;
        local_6 = local_6 + 1;
      } while (local_6 < 6);
    }
    local_8 = 0;
    do {
      if ((*pbVar1 != 0) && (uVar6 = 0, *pbVar1 != 0)) {
        do {
          iVar4 = FUN_1058_0314((-(uint)bVar7 & 0xfffc) + 7);
          piVar3 = (int *)FUN_1068_07c2((-(param_1 == 0) & 1U) + 2,0,local_8,iVar4 + 1);
          if (piVar3 == (int *)0x0) {
            return iVar2;
          }
          *(byte *)(*piVar3 + 9) = *(byte *)(*piVar3 + 9) | 1;
          iVar4 = FUN_1068_0162(0,0xffff,iVar2,piVar3);
          if (iVar4 == 0) {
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


