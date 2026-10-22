// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:02ea; signature and types are provisional.
// Calls: [FUN_1010_2118, FUN_1010_151c, FUN_1010_1dbc, FUN_1010_1276]
// Callers: [FUN_1098_25c2, FUN_1098_2d26, FUN_1008_26ec, FUN_1098_1824, FUN_1098_19b2, FUN_1098_2c68, FUN_1098_01fe, FUN_1098_18da, FUN_1098_194a]

uint __cdecl16far FUN_1010_02ea(undefined1 *param_1,uint param_2,uint param_3,int *param_4)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  int iVar4;
  uint uVar5;
  byte *pbVar6;
  uint local_8;
  
  uVar1 = param_2 * param_3;
  if (uVar1 == 0) {
    param_3 = 0;
  }
  else {
    pbVar6 = (byte *)(param_4 + 0x50);
    uVar5 = uVar1;
    if (((*(byte *)(param_4 + 3) & 0xc) == 0) && ((*pbVar6 & 1) == 0)) {
      local_8 = 0x200;
    }
    else {
      local_8 = param_4[0x51];
    }
    do {
      if ((((*(byte *)(param_4 + 3) & 8) == 0) && ((*pbVar6 & 1) == 0)) ||
         (uVar2 = param_4[1], uVar2 == 0)) {
        if (uVar5 < local_8) {
          iVar3 = FUN_1010_1276(*param_1,param_4);
          if (iVar3 == -1) break;
          param_1 = param_1 + 1;
          uVar5 = uVar5 - 1;
          local_8 = param_4[0x51];
          if (local_8 == 0) {
            local_8 = 1;
          }
        }
        else {
          if ((((*(byte *)(param_4 + 3) & 8) != 0) || ((*pbVar6 & 1) != 0)) &&
             (iVar3 = FUN_1010_151c(param_4), iVar3 != 0)) break;
          iVar3 = uVar5 - uVar5 % local_8;
          iVar4 = FUN_1010_1dbc();
          if ((iVar4 == -1) || (uVar5 = uVar5 - iVar4, iVar4 != iVar3)) {
            *(byte *)(param_4 + 3) = *(byte *)(param_4 + 3) | 0x20;
            break;
          }
          param_1 = param_1 + iVar4;
        }
      }
      else {
        if (uVar5 < uVar2) {
          uVar2 = uVar5;
        }
        FUN_1010_2118(*param_4,param_1,uVar2);
        uVar5 = uVar5 - uVar2;
        param_4[1] = param_4[1] - uVar2;
        param_1 = param_1 + uVar2;
        *param_4 = *param_4 + uVar2;
      }
    } while (uVar5 != 0);
    if (uVar5 != 0) {
      param_3 = (uVar1 - uVar5) / param_2;
    }
  }
  return param_3;
}


