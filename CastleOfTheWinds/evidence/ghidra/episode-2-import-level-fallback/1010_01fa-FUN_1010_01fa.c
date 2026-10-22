// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1010:01fa; signature and types are provisional.
// Calls: [FUN_1010_1c52, FUN_1010_2118, FUN_1010_11d2]
// Callers: [FUN_1008_260c, FUN_1098_1a1c, FUN_1098_0ba6, FUN_1018_0e2c, FUN_1098_2c68, FUN_1098_2876, FUN_1098_1b82, FUN_1098_2d26, FUN_1098_1ca0, FUN_1098_1d1e]

uint __cdecl16far FUN_1010_01fa(undefined1 *param_1,uint param_2,uint param_3,int *param_4)

{
  uint uVar1;
  uint uVar2;
  int iVar3;
  uint uVar4;
  uint uVar5;
  uint local_8;
  
  uVar1 = param_2 * param_3;
  if (uVar1 == 0) {
    param_3 = 0;
  }
  else {
    uVar5 = uVar1;
    if (((*(byte *)(param_4 + 3) & 0xc) == 0) && ((*(byte *)(param_4 + 0x50) & 1) == 0)) {
      local_8 = 0x200;
    }
    else {
      local_8 = param_4[0x51];
    }
    do {
      if ((((*(byte *)(param_4 + 3) & 0xc) == 0) && ((*(byte *)(param_4 + 0x50) & 1) == 0)) ||
         (uVar2 = param_4[1], uVar2 == 0)) {
        if (uVar5 < local_8) {
          iVar3 = FUN_1010_11d2(param_4);
          if (iVar3 == -1) break;
          *param_1 = (char)iVar3;
          param_1 = param_1 + 1;
          uVar4 = uVar5 - 1;
          local_8 = param_4[0x51];
        }
        else {
          uVar4 = uVar5 - uVar5 % local_8;
          iVar3 = FUN_1010_1c52();
          if (iVar3 == 0) {
            *(byte *)(param_4 + 3) = *(byte *)(param_4 + 3) | 0x10;
            uVar5 = uVar4;
            break;
          }
          if (iVar3 == -1) {
            *(byte *)(param_4 + 3) = *(byte *)(param_4 + 3) | 0x20;
            uVar5 = uVar4;
            break;
          }
          uVar4 = uVar4 - iVar3;
          param_1 = (undefined1 *)(uVar5 + iVar3);
        }
      }
      else {
        if (uVar5 < uVar2) {
          uVar2 = uVar5;
        }
        FUN_1010_2118(param_1,*param_4,uVar2);
        uVar4 = uVar5 - uVar2;
        param_4[1] = param_4[1] - uVar2;
        param_1 = param_1 + uVar2;
        *param_4 = *param_4 + uVar2;
      }
      uVar5 = uVar4;
    } while (uVar4 != 0);
    if (uVar5 != 0) {
      param_3 = (uVar1 - uVar5) / param_2;
    }
  }
  return param_3;
}


