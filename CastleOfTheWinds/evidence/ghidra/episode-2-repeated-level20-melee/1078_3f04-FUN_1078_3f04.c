// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3f04; signature and types are provisional.
// Calls: [FUN_1078_50d6, FUN_1078_5112]
// Callers: [FUN_1028_14c2]

undefined2 __stdcall16far FUN_1078_3f04(uint *param_1,undefined2 param_2,undefined2 param_3)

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
    iVar1 = FUN_1078_50d6(0x4000,0,param_3);
    goto joined_r0x10784003;
  case 1:
  case 0x17:
    iVar1 = FUN_1078_50d6(0x400,0,param_3);
    if (iVar1 != 0) goto LAB_1078_3f84;
    uVar2 = 2;
    break;
  case 2:
  case 0x18:
    iVar1 = FUN_1078_50d6(0x800,0,param_3);
    if (iVar1 != 0) goto LAB_1078_3f84;
    uVar2 = 4;
    break;
  case 3:
  case 0x19:
    iVar1 = FUN_1078_50d6(0x2000,0,param_3);
    if (iVar1 != 0) goto LAB_1078_3f84;
    uVar2 = 0x1000;
    break;
  case 4:
  case 0x1a:
    uVar2 = 0x1000;
    goto LAB_1078_3ffb;
  case 5:
  case 6:
  case 7:
  case 0xd:
  case 0x1b:
    uVar2 = 0x8000;
LAB_1078_3ffb:
    iVar1 = FUN_1078_50d6(uVar2,0,param_3);
joined_r0x10784003:
    if (iVar1 != 0) {
LAB_1078_3f84:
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
    goto switchD_1078_3f20_caseD_8;
  default:
    goto switchD_1078_3f20_default;
  }
  iVar1 = FUN_1078_5112(uVar2,param_3);
  if (iVar1 != 0) {
    *param_1 = (*param_1 << 2) / 3;
  }
switchD_1078_3f20_caseD_8:
  param_2 = 0;
switchD_1078_3f20_default:
  return param_2;
}


