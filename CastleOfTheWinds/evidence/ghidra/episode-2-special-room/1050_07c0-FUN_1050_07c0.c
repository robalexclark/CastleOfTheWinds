// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1050:07c0; signature and types are provisional.
// Calls: [FUN_1058_12d4, FUN_1058_07ea, FUN_1058_1df0, FUN_1058_1c70, FUN_1050_0000, FUN_1058_1dd6, FUN_1058_0e92, FUN_1058_02ac, FUN_1058_1fac, FUN_1058_0900, FUN_1058_0a58, FUN_1058_068a, FUN_1050_00a8, FUN_1058_10e4, FUN_1058_0eda, FUN_1058_0000, FUN_1058_23bc, FUN_1058_1352, FUN_1058_0470, FUN_1058_1972, FUN_1040_031a, FUN_1058_1838, FUN_1058_2100]
// Callers: [FUN_1038_24ce, FUN_1070_0a1a, FUN_1038_2012, FUN_1070_08a6, FUN_1050_1b10, FUN_1058_0470, FUN_1080_1880, FUN_1050_0ab2, FUN_10b8_0000, FUN_1008_3168, FUN_1058_0a58, FUN_1038_1da4]

/* WARNING: Globals starting with '_' overlap smaller symbols at the same address */

int __stdcall16far FUN_1050_07c0(undefined2 param_1,undefined2 param_2,int param_3,uint param_4)

{
  uint uVar1;
  int iVar2;
  uint *puVar3;
  
  if (param_3 == 0) {
    uVar1 = FUN_1040_031a(0x352);
    param_2 = 0;
    if (_UNK_1050_0a59 <= uVar1) {
      puVar3 = (uint *)0xa59;
      param_3 = 0;
      do {
        param_3 = param_3 + 1;
        puVar3 = puVar3 + 1;
      } while (*puVar3 <= uVar1);
    }
    if ((param_3 == 5) && (param_4 < 4)) {
      param_3 = 2;
    }
    if ((param_3 == 4) && (param_4 < 8)) {
      param_3 = 1;
    }
  }
  if ((param_3 == 0x10) || (param_3 == 0xf)) {
    iVar2 = FUN_1050_00a8();
  }
  else {
    iVar2 = FUN_1050_0000(1);
  }
  if (iVar2 == 0) {
    param_3 = 0;
  }
  else {
    param_3 = param_3 + -1;
    switch(param_3) {
    case 0:
      param_3 = FUN_1058_1352(param_1,param_4,param_2,iVar2);
      break;
    case 1:
      param_3 = FUN_1058_1972(param_1,param_4,param_2,iVar2);
      break;
    case 2:
      param_3 = FUN_1058_2100(param_1,param_4,param_2,iVar2);
      break;
    case 3:
      param_3 = FUN_1058_1df0(param_1,param_4,param_2,iVar2);
      break;
    case 4:
      param_3 = FUN_1058_0000(param_1,param_4,param_2,iVar2);
      break;
    case 5:
      param_3 = FUN_1058_23bc(param_1,param_4,param_2,iVar2);
      break;
    case 6:
      param_3 = FUN_1058_02ac(param_1,param_4,param_2,iVar2);
      break;
    case 7:
      param_3 = FUN_1058_1c70(param_1,param_4,param_2,iVar2);
      break;
    case 8:
      param_3 = FUN_1058_10e4(param_1,param_4,param_2,iVar2);
      break;
    case 9:
      param_3 = FUN_1058_07ea(param_1,param_4,param_2,iVar2);
      break;
    case 10:
      param_3 = FUN_1058_0eda(param_1,param_4,param_2,iVar2);
      break;
    case 0xb:
      param_3 = FUN_1058_0900(param_1,param_4,param_2,iVar2);
      break;
    case 0xc:
      param_3 = FUN_1058_1838(param_1,param_4,param_2,iVar2);
      break;
    case 0xd:
      param_3 = FUN_1058_068a(param_1,param_4,param_2,iVar2);
      break;
    case 0xe:
      param_3 = FUN_1058_0470(param_1,param_4,param_2,iVar2);
      break;
    case 0xf:
      param_3 = FUN_1058_0a58(param_1,param_4,param_2,iVar2);
      break;
    case 0x10:
      param_3 = FUN_1058_0e92(param_1,param_4,param_2,iVar2);
      break;
    case 0x11:
      param_3 = FUN_1058_1fac(param_1,param_4,param_2,iVar2);
      break;
    case 0x12:
      param_3 = FUN_1058_12d4(param_1,param_4,param_2,iVar2);
      break;
    case 0x13:
      param_3 = FUN_1058_1dd6(param_1,param_4,param_2,iVar2);
    }
  }
  return param_3;
}


