// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1078:3e3a; signature and types are provisional.
// Calls: [FUN_1078_50d6]
// Callers: [FUN_1028_14c2]

undefined2 __stdcall16far FUN_1078_3e3a(undefined2 param_1,undefined2 param_2)

{
  undefined2 uVar1;
  undefined2 uVar2;
  
  switch(param_1) {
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
    uVar1 = 0x10;
    break;
  case 1:
  case 0x17:
    uVar1 = 1;
    break;
  case 2:
  case 0x18:
    uVar1 = 2;
    break;
  case 3:
  case 0x19:
    uVar1 = 8;
    break;
  case 4:
  case 0x1a:
    uVar1 = 4;
    break;
  case 5:
  case 6:
  case 7:
  case 0xd:
  case 0x1b:
    uVar1 = 0x20;
    break;
  case 8:
  case 9:
  case 0xe:
  case 0x11:
  case 0x12:
  case 0x13:
  case 0x23:
    uVar1 = 0;
    uVar2 = 1;
    goto LAB_1078_3ef4;
  case 10:
  case 0xb:
  case 0xc:
  case 0x21:
  case 0x24:
    return 0;
  case 0xf:
    uVar1 = 0x100;
    uVar2 = 0;
    goto LAB_1078_3ef4;
  case 0x10:
    uVar1 = 0x80;
    break;
  default:
    goto switchD_1078_3e55_default;
  }
  uVar2 = 0;
LAB_1078_3ef4:
  param_1 = FUN_1078_50d6(uVar1,uVar2,param_2);
switchD_1078_3e55_default:
  return param_1;
}


