// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1090:01e0; signature and types are provisional.
// Calls: [FUN_1068_070a, FUN_1090_364a, FUN_1000_1e12, FUN_1090_1036, FUN_1090_116a, FUN_1090_1f96, FUN_1090_11bc, FUN_1090_0e90, FUN_1090_136c, FUN_1090_1308, FUN_1090_13a4, FUN_1090_07b4, FUN_1090_1112, FUN_1090_0f68, FUN_1000_1e7a]
// Callers: [FUN_1068_070a, FUN_1090_00e4]

undefined2 __stdcall16far FUN_1090_01e0(undefined2 param_1,int param_2)

{
  undefined2 uVar1;
  undefined2 uVar2;
  undefined2 uVar3;
  
  switch(param_2) {
  case 0:
    uVar3 = 0x14;
    uVar2 = 8;
    goto LAB_1090_0257;
  case 1:
    FUN_1090_0f68();
    break;
  case 2:
  case 3:
  case 6:
  case 7:
  case 0xd:
  case 0xf:
  case 0x10:
  case 0x17:
  case 0x18:
  case 0x1c:
  case 0x1d:
  case 0x1f:
  case 0x21:
  case 0x22:
  case 0x23:
    if (DAT_10d8_4fce != '\x01') {
      FUN_1000_1e7a(1);
    }
    FUN_1090_07b4(param_2);
    return 1;
  case 4:
    FUN_1090_11bc();
    break;
  case 5:
    FUN_1090_0e90(param_1);
    break;
  case 8:
    FUN_1090_1112(param_1);
    break;
  case 9:
    FUN_1090_1036();
    break;
  case 10:
    FUN_1090_1308();
    break;
  case 0xb:
    FUN_1090_116a(param_1);
    break;
  case 0xc:
    uVar1 = 0x78;
    goto LAB_1090_02c1;
  case 0xe:
    uVar3 = 0x28;
    uVar2 = 0x10;
    goto LAB_1090_0257;
  case 0x11:
    FUN_1090_136c();
    break;
  case 0x12:
  case 0x13:
  case 0x14:
  case 0x15:
  case 0x16:
    FUN_1090_13a4(param_2);
    break;
  case 0x19:
    FUN_1090_1f96();
    break;
  case 0x1a:
    uVar1 = 0x7e;
LAB_1090_02c1:
    uVar3 = 0;
    uVar2 = 0;
    goto LAB_1090_025d;
  case 0x1b:
    uVar3 = 0x3c;
    uVar2 = 0x18;
    goto LAB_1090_0257;
  case 0x1e:
    uVar3 = 100;
    uVar2 = 0x20;
LAB_1090_0257:
    uVar1 = 100;
LAB_1090_025d:
    FUN_1068_070a(1,0,uVar2,0,uVar3,uVar1);
    break;
  case 0x20:
    FUN_1090_364a();
  }
  FUN_1000_1e12(*(undefined2 *)(param_2 * 0xc + 0x562));
  return 0;
}


