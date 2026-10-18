// Ghidra-generated pseudocode, not original source. SHA256 e90d202717882449196cc087bc2231d2c94a17a553c4b5dfa4c91ed4c718c3b0
// Entry 1090:1d44; signature and types are provisional.
// Calls: [FUN_1090_2c0c, FUN_1090_2c48]
// Callers: [FUN_1040_149e]

undefined2 __stdcall16far FUN_1090_1d44(uint *param_1,undefined2 param_2,undefined2 param_3)

{
  int iVar1;
  undefined2 uVar2;
  
  switch(param_2) {
  case 0:
  case 0x14:
  case 0x15:
  case 0x16:
  case 0x1c:
  case 0x1d:
  case 0x1e:
  case 0x1f:
  case 0x20:
  case 0x22:
    iVar1 = FUN_1090_2c0c(0x4000,0,param_3);
    goto joined_r0x10901e43;
  case 1:
  case 0x17:
    iVar1 = FUN_1090_2c0c(0x400,0,param_3);
    if (iVar1 != 0) goto LAB_1090_1dc4;
    uVar2 = 2;
    break;
  case 2:
  case 0x18:
    iVar1 = FUN_1090_2c0c(0x800,0,param_3);
    if (iVar1 != 0) goto LAB_1090_1dc4;
    uVar2 = 4;
    break;
  case 3:
  case 0x19:
    iVar1 = FUN_1090_2c0c(0x2000,0,param_3);
    if (iVar1 != 0) goto LAB_1090_1dc4;
    uVar2 = 0x1000;
    break;
  case 4:
  case 0x1a:
    uVar2 = 0x1000;
    goto LAB_1090_1e3b;
  case 5:
  case 6:
  case 7:
  case 0xd:
  case 0x1b:
    uVar2 = 0x8000;
LAB_1090_1e3b:
    iVar1 = FUN_1090_2c0c(uVar2,0,param_3);
joined_r0x10901e43:
    if (iVar1 != 0) {
LAB_1090_1dc4:
      *param_1 = *param_1 >> 1;
      return 1;
    }
  case 8:
  case 9:
  case 10:
  case 0xb:
  case 0xc:
  case 0xe:
  case 0xf:
  case 0x10:
  case 0x11:
  case 0x12:
  case 0x13:
  case 0x21:
  case 0x23:
  case 0x24:
    goto switchD_1090_1d60_caseD_8;
  default:
    goto switchD_1090_1d60_default;
  }
  iVar1 = FUN_1090_2c48(uVar2,param_3);
  if (iVar1 != 0) {
    *param_1 = (*param_1 << 2) / 3;
  }
switchD_1090_1d60_caseD_8:
  param_2 = 0;
switchD_1090_1d60_default:
  return param_2;
}


